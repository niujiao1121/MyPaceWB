using System;
using System.Reflection;
using BepInEx.Configuration;
using Bulbul;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace MyPaceWB
{
    public sealed partial class Plugin
    {
        SettingUI settings;
        RectTransform section;
        ScrollRect graphicsScroll;
        Slider source;
        TextMeshProUGUI titleSource, status;
        InteractableUI leftSource, rightSource;
        InteractableUI yes, no, myPaceOnly, everywhere, automatic, manual;
        Slider amount;
        Action refreshValues;
        Action refreshText;
        LanguageSupplier languages;
        GameLanguageType displayedLanguage;
        InterfaceText words;
        float nextAttach;
        bool hotJump, uiError, refresh, wasVisible, f8Down, f9Down;
        int scrollFrames;
        string lastStatus;
        RectTransform scrollFrame, pageTitle, divider, resetButton;
        VerticalLayoutGroup rows;
        Vector2 originalMin, originalMax;
        RectOffset originalPadding;
        bool boundsApplied;
        float lastPanelHeight;

        // ScrollRect drives its viewport and scrollbar. Resize their common parent
        // instead, so automatic scrollbar layout cannot undo the clipping boundary.
        void FitScrollFrame()
        {
            if (!scrollFrame || !scrollFrame.gameObject.activeInHierarchy) return;
            var panel = (RectTransform)scrollFrame.parent;
            float height = panel.rect.height;
            if (height <= 0 || (boundsApplied && Mathf.Approximately(lastPanelHeight,height))) return;
            float anchorTop = panel.rect.yMin + scrollFrame.anchorMax.y * height;
            float anchorBottom = panel.rect.yMin + scrollFrame.anchorMin.y * height;
            var limits = GraphicsBounds.Fit(anchorTop + originalMax.y, anchorBottom + originalMin.y,
                originalPadding.top, pageTitle.localPosition.y + pageTitle.rect.yMin,
                divider.localPosition.y + divider.rect.yMin, resetButton.localPosition.y + resetButton.rect.yMax);
            boundsApplied = true;
            lastPanelHeight = height;
            scrollFrame.offsetMin = new Vector2(originalMin.x,limits.Bottom - anchorBottom);
            scrollFrame.offsetMax = new Vector2(originalMax.x,limits.Top - anchorTop);
            rows.padding = new RectOffset(originalPadding.left,originalPadding.right,
                                          limits.Padding,originalPadding.bottom);
            LayoutRebuilder.MarkLayoutForRebuild(graphicsScroll.content);
            LayoutRebuilder.MarkLayoutForRebuild(scrollFrame);
            Logger.LogInfo("Graphics viewport fitted below header. Height: "+(limits.Top-limits.Bottom));
        }

        T Field<T>(string name) where T : class
        {
            FieldInfo f = typeof(SettingUI).GetField(name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var value = f == null ? null : f.GetValue(settings) as T;
            if (value == null) throw new MissingFieldException("SettingUI",name);
            return value;
        }

        // Only create controls under the PC graphics ScrollRect. Each row uses
        // the same 1260-unit coordinate system as the original RenderScale row.
        static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0,1);
            rt.pivot = new Vector2(0,.5f);
            rt.sizeDelta = new Vector2(w,h);
            rt.anchoredPosition = new Vector2(x,-y);
            rt.localScale = Vector3.one;
        }
        void SetCaption(TextMeshProUGUI text, TextMeshProUGUI original, Label key)
        {
            // All controls are cloned under an inactive parent. Only remove the
            // copy's localization reference, so a language refresh can't re-label it.
            foreach (var c in text.GetComponents<MonoBehaviour>()) {
                if (c && c.GetType().Name=="TextLocalizationBehaviour") {
                    c.enabled=false; Destroy(c);
                }
            }
            text.raycastTarget = false;
            text.enableWordWrapping = false;
            text.text = words[key];
            float maximum = text.enableAutoSizing ? text.fontSizeMax : text.fontSize;
            if (maximum>0) {
                text.fontSizeMin = maximum*.58f;
                text.fontSizeMax = maximum;
                text.enableAutoSizing = true;
            }
            refreshText += delegate {
                // The game's localization behaviour owns the original's font and
                // material. Mirror those after localization, including numeric fields.
                if (original && original.font) {
                    text.font = original.font;
                    if (original.fontSharedMaterial) text.fontSharedMaterial = original.fontSharedMaterial;
                }
                if (key!=Label.Dynamic) text.text=words[key];
            };
        }
        TextMeshProUGUI Caption(Label key, float y,float x=324,float width=340)
        {
            var t = Instantiate(titleSource,section,false);
            t.name = "WB " + key;
            Place(t.rectTransform,x,y,width,41.7f);
            SetCaption(t,titleSource,key);
            t.alignment=TextAlignmentOptions.MidlineLeft;
            t.gameObject.SetActive(true);
            return t;
        }
        InteractableUI Choice(InteractableUI template,Label key,float x,float y,Action click,float width=203.5f)
        {
            var c=Instantiate(template,section,false);
            c.name = "WB " + key;
            Place((RectTransform)c.transform,x,y,width,39.8f);
            var button=c.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent();
            button.interactable = true;
            var text=c.GetComponentInChildren<TextMeshProUGUI>(true);
            SetCaption(text,template.GetComponentInChildren<TextMeshProUGUI>(true),key);
            text.alignment=TextAlignmentOptions.Center;
            c.gameObject.SetActive(true);
            c.Setup();
            button.onClick.AddListener(delegate { click(); refresh=true; });
            return c;
        }
        Slider Bar(Label key, float y, ConfigEntry<float> entry,float min,float max,float factor,string format)
        {
            Caption(key,y,324,208);
            var number=Caption(Label.Dynamic,y,535,115);
            number.alignment=TextAlignmentOptions.MidlineRight;
            var slider=Instantiate(source,section,false);
            slider.name = "WB " + key;
            slider.onValueChanged = new Slider.SliderEvent();
            slider.interactable=true;
            slider.wholeNumbers=true;
            slider.minValue=min;
            slider.maxValue=max;
            Place((RectTransform)slider.transform,670.83f,y,402.74f,25.6f);
            slider.gameObject.SetActive(true);
            slider.onValueChanged.AddListener(delegate(float v) {
                entry.Value=v/factor;
                number.text=entry.Value.ToString(format,words.Culture);
            });
            refreshValues+=delegate {
                slider.SetValueWithoutNotify(entry.Value*factor);
                number.text=entry.Value.ToString(format,words.Culture);
            };
            return slider;
        }
        void Attach()
        {
            displayedLanguage=languages.Language.CurrentValue;
            words=InterfaceText.For(displayedLanguage);
            source=Field<Slider>("_renderScaleSlider");
            var row=source.transform.parent;
            titleSource=row.Find("TitleText").GetComponent<TextMeshProUGUI>();
            leftSource=Field<InteractableUI>("_borderlessFullscreenInteractableUI");
            rightSource=Field<InteractableUI>("_windowedInteractableUI");
            var content=(RectTransform)row.parent;
            var layout=content.GetComponent<VerticalLayoutGroup>();
            graphicsScroll=content.parent.parent.GetComponent<ScrollRect>();
            if(!layout || !graphicsScroll || graphicsScroll.content!=content || !titleSource)
                throw new InvalidOperationException("Unexpected graphics layout.");
            scrollFrame=(RectTransform)graphicsScroll.transform;
            var panel=scrollFrame.parent;
            pageTitle=panel.Find("Title") as RectTransform;
            divider=panel.Find("BackLine") as RectTransform;
            resetButton=panel.Find("GraphicInitButton") as RectTransform;
            if (!pageTitle || !divider || !resetButton || graphicsScroll.viewport!=content.parent)
                throw new InvalidOperationException("Unexpected graphics header or viewport.");
            rows=layout;
            originalMin=scrollFrame.offsetMin;
            originalMax=scrollFrame.offsetMax;
            originalPadding=rows.padding;
            var group=new GameObject("My Pace White Balance",typeof(RectTransform),typeof(LayoutElement));
            group.SetActive(false);
            group.layer=row.gameObject.layer;
            section=(RectTransform)group.transform;
            section.SetParent(content,false);
            section.sizeDelta=new Vector2(1260,462);
            var sizing=group.GetComponent<LayoutElement>();
            sizing.preferredWidth=1260; sizing.preferredHeight=462; sizing.minHeight=462;
            if(layout.reverseArrangement) section.SetAsFirstSibling();
            else section.SetAsLastSibling();
            Caption(Label.Title,44);
            yes=Choice(leftSource,Label.On,669.77f,44,delegate {on.Value=true;});
            no=Choice(rightSource,Label.Off,875.67f,44,delegate {on.Value=false;});
            // Eight rows within the original 462-unit viewport, including F8 navigation.
            Caption(Label.Scope,96);
            myPaceOnly=Choice(leftSource,Label.MyPace,669.77f,96,delegate {allModes.Value=false;});
            everywhere=Choice(rightSource,Label.AllModes,875.67f,96,delegate {allModes.Value=true;});
            Caption(Label.Mode,148);
            automatic=Choice(leftSource,Label.Auto,669.77f,148,delegate {auto.Value=true;});
            manual=Choice(rightSource,Label.Manual,875.67f,148,delegate {auto.Value=false;});
            amount=Bar(Label.Strength,200,strength,0,100,100,"0%");
            Bar(Label.Temperature,252,warmth,-75,75,1,"+0;-0;0");
            Bar(Label.Tint,304,tint,-60,60,1,"+0;-0;0");
            Bar(Label.Exposure,356,exposure,-150,100,100,"+0.00;-0.00;0.00");
            status=Caption(Label.Dynamic,408,324,420);
            status.fontSizeMax *= .86f;
            Choice(rightSource,Label.Reset,795.8f,408,delegate {
                on.Value=true;allModes.Value=false;auto.Value=true;strength.Value=.70f;
                warmth.Value=0;tint.Value=0;exposure.Value=-.35f;
            },283.1f);
            group.SetActive(true);
            LayoutRebuilder.MarkLayoutForRebuild(content);
            refresh=true;
            Logger.LogInfo("White balance integrated into Graphics settings.");
        }
        void RemoveSettings()
        {
            if (boundsApplied) {
                if (scrollFrame) {
                    scrollFrame.offsetMin=originalMin;
                    scrollFrame.offsetMax=originalMax;
                    LayoutRebuilder.MarkLayoutForRebuild(scrollFrame);
                }
                if (rows) rows.padding=originalPadding;
            }
            boundsApplied=false; scrollFrame=null; rows=null;
            if (section) { section.gameObject.SetActive(false); Destroy(section.gameObject); }
            refreshText=null; languages=null; words=null;
            section=null; refreshValues=null; lastStatus=null; wasVisible=false;
        }
        void RefreshLanguage(GameLanguageType language)
        {
            if (wasVisible && language==displayedLanguage) return;
            if (language!=displayedLanguage) {
                words=InterfaceText.For(language);
                displayedLanguage=language;
            }
            refreshText();
            lastStatus=null;
            refresh=true;
        }
        void JumpToSettings()
        {
            if (settings.IsActive() && section.gameObject.activeInHierarchy &&
                graphicsScroll.verticalNormalizedPosition < .05f) {
                Field<Button>("_closeButton").onClick.Invoke();
                return;
            }
            if (!settings.IsActive()) {
                var open=Field<InteractableUI>("_facilityOpenButton").GetComponent<Button>();
                if (!open || !open.isActiveAndEnabled || !open.IsInteractable()) return;
                open.onClick.Invoke();
            }
            scrollFrames=18;
        }
        void UpdateSettings()
        {
            if (uiError) return;
            try {
                if (!settings || !section) {
                    if(!room || Time.unscaledTime<nextAttach) return;
                    nextAttach=Time.unscaledTime+1;
                    settings=FindObjectOfType<SettingUI>(true);
                    if (!settings) return;
                    RemoveSettings();
                    // An inactive settings prefab may be found before dependency injection.
                    var field=typeof(SettingUI).GetField("_languageSupplier",
                        BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
                    if (field==null) throw new MissingFieldException("SettingUI","_languageSupplier");
                    languages=field.GetValue(settings) as LanguageSupplier;
                    if (languages==null) return;
                    Attach();
                }
                if (hotJump) { hotJump=false; JumpToSettings(); }
                if (section.gameObject.activeInHierarchy) FitScrollFrame();
                if (scrollFrames>0) {
                    --scrollFrames;
                    if (settings.IsActive()) {
                        if(!section.gameObject.activeInHierarchy) {
                            Field<SettingService>("_settingService").SelectSettingType(SettingType.Graphic);
                        }
                        if (section.gameObject.activeInHierarchy) {
                            FitScrollFrame();
                            LayoutRebuilder.ForceRebuildLayoutImmediate(scrollFrame);
                            graphicsScroll.StopMovement();
                            graphicsScroll.verticalNormalizedPosition=0;
                            scrollFrames=Math.Min(scrollFrames,2);
                        }
                    }
                }
                if(!section.gameObject.activeInHierarchy) { wasVisible=false;return; }
                RefreshLanguage(languages.Language.CurrentValue);
                if(!wasVisible || refresh) {
                    refresh=false;wasVisible=true;
                    yes.SetUseUI(on.Value,true);no.SetUseUI(!on.Value,true);
                    myPaceOnly.SetUseUI(!allModes.Value,true);everywhere.SetUseUI(allModes.Value,true);
                    automatic.SetUseUI(auto.Value,true);manual.SetUseUI(!auto.Value,true);
                    amount.interactable=auto.Value;
                    refreshValues();
                }
                string message=words[failed ? Label.Paused : !on.Value ? Label.Original :
                    !transition.Requested ? (allModes.Value ? Label.Paused : Label.Waiting) :
                    !auto.Value ? Label.ManualStatus : !SystemInfo.supportsAsyncGPUReadback ? Label.ManualOnly :
                    transition.Measured ? Label.Active : Label.Measuring];
                if(message!=lastStatus) { lastStatus=message;status.text=message; }
            } catch(Exception ex) {
                uiError=true;RemoveSettings();
                Logger.LogError("Could not attach to Settings. F9 remains available. "+ex);
            }
        }
        void OnApplicationFocus(bool focus) { if(!focus) f8Down=f9Down=false; }
        void OnGUI()
        {
            var e=Event.current;
            if(e.keyCode!=KeyCode.F8 && e.keyCode!=KeyCode.F9) return;
            if(e.type==EventType.KeyUp) {
                if(e.keyCode==KeyCode.F8) f8Down=false; else f9Down=false;
                return;
            }
            if(e.type!=EventType.KeyDown || e.alt || e.control || e.shift) return;
            if(e.keyCode==KeyCode.F8 && !f8Down) {f8Down=true;hotJump=true;}
            if(e.keyCode==KeyCode.F9 && !f9Down) {
                f9Down=true;on.Value=!on.Value;refresh=true;
                Logger.LogInfo("F9 correction enabled: "+on.Value);
            }
            e.Use();
        }
    }
}
