using System;
using System.Globalization;
using Bulbul;

namespace MyPaceWB
{
    internal enum Label
    {
        Title, On, Off, Scope, MyPace, AllModes, Mode, Auto, Manual, Strength, Temperature, Tint, Exposure, Reset,
        Paused, Original, Waiting, ManualStatus, ManualOnly, Active, Measuring,
        Dynamic
    }

    internal sealed class InterfaceText
    {
        readonly string[] strings;
        internal readonly CultureInfo Culture;
        internal string this[Label key] { get { return key == Label.Dynamic ? "" : strings[(int)key]; } }

        InterfaceText(string culture, params string[] words)
        {
            if (words.Length != (int)Label.Dynamic) throw new ArgumentException("Incomplete translation: " + culture);
            strings = words;
            Culture = CultureInfo.GetCultureInfo(culture);
        }

        internal static InterfaceText For(GameLanguageType language)
        {
            switch (language) {
                case GameLanguageType.ChineseSimplified:
                    return new InterfaceText("zh-CN",
                        "白平衡", "开启", "关闭", "作用范围", "仅自己的节奏", "所有模式", "调节方式", "自动", "手动",
                        "自动强度", "色温", "色调", "曝光补偿 (EV)", "恢复白平衡默认值",
                        "校正已暂停", "原画", "等待进入自己的节奏", "手动校正", "仅支持手动校正", "自动校正中", "正在测光");
                case GameLanguageType.ChineseTraditional:
                    return new InterfaceText("zh-TW",
                        "白平衡", "開啟", "關閉", "套用範圍", "僅隨心節奏", "所有模式", "調整方式", "自動", "手動",
                        "自動強度", "色溫", "色調", "曝光補償 (EV)", "重設白平衡",
                        "校正已暫停", "原始畫面", "等待進入隨心節奏", "手動校正", "僅支援手動校正", "自動校正中", "正在測光");
                case GameLanguageType.Japanese:
                    return new InterfaceText("ja-JP",
                        "ホワイトバランス", "オン", "オフ", "適用範囲", "マイペースのみ", "全モード", "調整方法", "自動", "手動",
                        "自動補正の強さ", "色温度", "色かぶり補正", "露出補正 (EV)", "ホワイトバランスをリセット",
                        "補正を一時停止中", "補正なし", "マイペースに切り替えると有効", "手動補正", "手動補正のみ対応", "自動補正中", "測光中");
                case GameLanguageType.Korean:
                    return new InterfaceText("ko-KR",
                        "화이트 밸런스", "켜기", "끄기", "적용 범위", "마이 페이스만", "모든 모드", "조정 방식", "자동", "수동",
                        "자동 보정 강도", "색온도", "색조", "노출 보정 (EV)", "화이트 밸런스 초기화",
                        "보정 일시 중지", "원본 화면", "마이 페이스 모드 대기 중", "수동 보정", "수동 보정만 지원", "자동 보정 중", "측광 중");
                case GameLanguageType.Portuguese:
                    return new InterfaceText("pt-BR",
                        "Balanço de branco", "Ativado", "Desativado", "Aplicar em", "No seu ritmo", "Todos os modos", "Ajuste", "Automático", "Manual",
                        "Intensidade", "Temperatura", "Matiz", "Exposição (EV)", "Redefinir balanço de branco",
                        "Correção em pausa", "Imagem original", "Aguardando o modo no seu ritmo", "Correção manual", "Apenas correção manual", "Correção automática", "Medindo a luz");
                case GameLanguageType.Russian:
                    return new InterfaceText("ru-RU",
                        "Баланс белого", "Вкл.", "Выкл.", "Применять", "В своём темпе", "Все режимы", "Режим", "Авто", "Вручную",
                        "Сила коррекции", "Температура", "Оттенок", "Экспозиция (EV)", "Сбросить баланс белого",
                        "Коррекция приостановлена", "Без коррекции", "Ожидание режима «В своём темпе»", "Ручная коррекция", "Только ручная коррекция", "Автокоррекция", "Замер освещения");
                case GameLanguageType.English:
                default:
                    return new InterfaceText("en-US",
                        "White balance", "On", "Off", "Apply to", "Side by Side only", "All modes", "Adjustment", "Auto", "Manual",
                        "Auto strength", "Temperature", "Tint", "Exposure (EV)", "Reset white balance",
                        "Correction paused", "Original image", "Waiting for Side by Side", "Manual correction", "Manual correction only", "Auto correction active", "Metering");
            }
        }
    }
}
