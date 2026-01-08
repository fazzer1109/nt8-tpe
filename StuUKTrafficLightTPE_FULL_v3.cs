#region Using declarations
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

using NinjaTrader.Data;
using NinjaTrader.Gui.Chart;
using NinjaTrader.NinjaScript;

using SharpDX;
using SharpDX.Direct2D1;
using SharpDX.DirectWrite;

using System.Windows.Input;                 // MouseButtonEventArgs
using System.Windows.Media;                 // Alert() brushes
using WpfPoint = System.Windows.Point;      // ✅ avoid SharpDX.Point collision
#endregion

#region SharpDX aliases
using DxBrush      = SharpDX.Direct2D1.SolidColorBrush;
using DxTextFormat = SharpDX.DirectWrite.TextFormat;
using DxTextLayout = SharpDX.DirectWrite.TextLayout;
using DxEllipse    = SharpDX.Direct2D1.Ellipse;
#endregion

public enum StuUK_TPE_HtfConflictMode
{
    ForceStandAside = 1,
    KeepStateAddCounterTrend = 2
}

public enum StuUK_TPE_PressureMode
{
    Smoothed = 1,   // default: less erratic
    Instant  = 2
}

public enum StuUK_TPE_ConfidenceLabels
{
    ConfidenceOnly = 1, // default: show Confidence text instead of BUY/SELL
    ClassicBuySell = 2
}

namespace NinjaTrader.NinjaScript.Indicators
{
    public class StuUKTrafficLightTPE : Indicator
    {
        // ───────── PANEL ─────────
        [Range(0, 3)]
        [NinjaScriptProperty]
        [Display(Name = "Anchor Index (0=TR,1=TL,2=BR,3=BL)", GroupName = "Panel", Order = 1)]
        public int AnchorIndex { get; set; } = 0;

        [Range(0, 10)]
        [NinjaScriptProperty]
        [Display(Name = "Panel Stack Index (0–10)", GroupName = "Panel", Order = 2)]
        public int PanelStackIndex { get; set; } = 0;

        [Range(0, 40)]
        [NinjaScriptProperty]
        [Display(Name = "Margin (px)", GroupName = "Panel", Order = 3)]
        public int MarginPx { get; set; } = 12;

        [Range(0, 60)]
        [NinjaScriptProperty]
        [Display(Name = "Stack Spacing (px)", GroupName = "Panel", Order = 4)]
        public int StackSpacingPx { get; set; } = 10;

        [Range(160, 900)]
        [NinjaScriptProperty]
        [Display(Name = "Panel Width (px)", GroupName = "Panel", Order = 5)]
        public int PanelWidth { get; set; } = 300;

        [Range(120, 900)]
        [NinjaScriptProperty]
        [Display(Name = "Panel Height (px)", GroupName = "Panel", Order = 6)]
        public int PanelHeight { get; set; } = 300;

        [Range(10, 34)]
        [NinjaScriptProperty]
        [Display(Name = "State Font Size", GroupName = "Panel", Order = 7)]
        public int StateFontSize { get; set; } = 18;

        [Range(10, 28)]
        [NinjaScriptProperty]
        [Display(Name = "WHY Font Size", GroupName = "Panel", Order = 8)]
        public int WhyFontSize { get; set; } = 14;

        [Range(9, 24)]
        [NinjaScriptProperty]
        [Display(Name = "Details Font Size", GroupName = "Panel", Order = 9)]
        public int DetailsFontSize { get; set; } = 13;

        [NinjaScriptProperty]
        [Display(Name = "Show Details", GroupName = "Panel", Order = 10)]
        public bool ShowDetails { get; set; } = true;

        [Range(6, 30)]
        [NinjaScriptProperty]
        [Display(Name = "Inner Padding (px)", GroupName = "Panel", Order = 11)]
        public int InnerPaddingPx { get; set; } = 12;

        [Range(0, 18)]
        [NinjaScriptProperty]
        [Display(Name = "Corner Radius (px)", GroupName = "Panel", Order = 12)]
        public int CornerRadiusPx { get; set; } = 10;

        [NinjaScriptProperty]
        [Display(Name = "Auto-size Panel to Text", GroupName = "Panel", Order = 13)]
        public bool AutoSizePanel { get; set; } = true;

        [NinjaScriptProperty]
        [Display(Name = "Auto-size Stable (Use Max Templates)", GroupName = "Panel", Order = 14)]
        public bool AutoSizeStable { get; set; } = true;

        [Range(220, 900)]
        [NinjaScriptProperty]
        [Display(Name = "Auto Max Width (px)", GroupName = "Panel", Order = 15)]
        public int AutoMaxWidth { get; set; } = 620;

        [Range(220, 900)]
        [NinjaScriptProperty]
        [Display(Name = "Auto Max Height (px)", GroupName = "Panel", Order = 16)]
        public int AutoMaxHeight { get; set; } = 620;

        [NinjaScriptProperty]
        [Display(Name = "Show Hide/Show Button", GroupName = "Panel", Order = 17)]
        public bool ShowToggleButton { get; set; } = true;

        // ───────── CLOCK ─────────
        [NinjaScriptProperty]
        [Display(Name = "Show Clock (EST)", GroupName = "Panel", Order = 18)]
        public bool ShowClock { get; set; } = true;

        [Range(36, 160)]
        [NinjaScriptProperty]
        [Display(Name = "Clock Size (px)", GroupName = "Panel", Order = 19)]
        public int ClockSizePx { get; set; } = 86;

        [NinjaScriptProperty]
        [Display(Name = "Show Digital Time", GroupName = "Panel", Order = 20)]
        public bool ShowDigitalTime { get; set; } = true;

        // ───────── ALIGNMENT LIGHTS ─────────
        [NinjaScriptProperty]
        [Display(Name = "Show 15m–240m Alignment Lights", GroupName = "Alignment", Order = 1)]
        public bool ShowAlignmentLights { get; set; } = true;

        [NinjaScriptProperty]
        [Display(Name = "Show Overall ALIGN Light", GroupName = "Alignment", Order = 2)]
        public bool ShowOverallAlignment { get; set; } = true;

        [Range(1, 30)]
        [NinjaScriptProperty]
        [Display(Name = "Alignment Smoothing (bars)", GroupName = "Alignment", Order = 3)]
        public int AlignSmoothBars { get; set; } = 4;

        [Range(0, 50)]
        [NinjaScriptProperty]
        [Display(Name = "Alignment Neutral Threshold (ticks)", GroupName = "Alignment", Order = 4)]
        public int AlignNeutralTicks { get; set; } = 2;

        // ───────── GAUGE ─────────
        [NinjaScriptProperty]
        [Display(Name = "Show +/- Gauge", GroupName = "Gauge", Order = 1)]
        public bool ShowGauge { get; set; } = true;

        [Range(8, 40)]
        [NinjaScriptProperty]
        [Display(Name = "Gauge Width (px)", GroupName = "Gauge", Order = 2)]
        public int GaugeWidthPx { get; set; } = 18;

        [Range(1, 100)]
        [NinjaScriptProperty]
        [Display(Name = "Gauge Sensitivity (ticks)", GroupName = "Gauge", Order = 3)]
        public int GaugeSensitivityTicks { get; set; } = 10;

        [Range(3, 7)]
        [NinjaScriptProperty]
        [Display(Name = "Gauge Segments Per Side (3–7)", GroupName = "Gauge", Order = 4)]
        public int GaugeBandsPerSide { get; set; } = 6;

        [NinjaScriptProperty]
        [Display(Name = "Gauge Show Numeric %", GroupName = "Gauge", Order = 5)]
        public bool GaugeShowNumericPct { get; set; } = true;

        [NinjaScriptProperty]
        [Display(Name = "Gauge Show BUY/SELL Labels", GroupName = "Gauge", Order = 6)]
        public bool GaugeShowSideLabels { get; set; } = true;

        // ───────── HTF ─────────
        [NinjaScriptProperty]
        [Display(Name = "Auto HTF Mapping", GroupName = "HTF", Order = 1)]
        public bool AutoHtfMapping { get; set; } = true;

        [Range(0, 1440)]
        [NinjaScriptProperty]
        [Display(Name = "HTF Minutes Override (0=auto)", GroupName = "HTF", Order = 2)]
        public int HtfMinutesOverride { get; set; } = 0;

        [NinjaScriptProperty]
        [Display(Name = "HTF Can Override WHY", GroupName = "HTF", Order = 3)]
        public bool HtfOverridesWhy { get; set; } = true;

        [NinjaScriptProperty]
        [Display(Name = "HTF Conflict Mode (1=StandAside, 2=CounterTrend)", GroupName = "HTF", Order = 4)]
        public StuUK_TPE_HtfConflictMode HtfConflictMode { get; set; } = StuUK_TPE_HtfConflictMode.KeepStateAddCounterTrend;

        // ───────── CONTEXT ─────────
        [Range(5, 60)]
        [NinjaScriptProperty]
        [Display(Name = "ADR Days", GroupName = "Context", Order = 1)]
        public int AdrDays { get; set; } = 14;

        [Range(0.0, 300.0)]
        [NinjaScriptProperty]
        [Display(Name = "Min ADR% (Today vs ADR)", GroupName = "Context", Order = 2)]
        public double MinAdrPct { get; set; } = 10.0;

        // ───────── PRESSURE / CONFIDENCE ─────────
        [NinjaScriptProperty]
        [Display(Name = "Pressure Mode (1=Smoothed, 2=Instant)", GroupName = "Pressure", Order = 1)]
        public StuUK_TPE_PressureMode PressureMode { get; set; } = StuUK_TPE_PressureMode.Smoothed;

        [Range(1, 50)]
        [NinjaScriptProperty]
        [Display(Name = "Pressure Smooth Bars", GroupName = "Pressure", Order = 2)]
        public int PressureSmoothBars { get; set; } = 12;

        [NinjaScriptProperty]
        [Display(Name = "Pressure slope colouring", GroupName = "Pressure", Order = 3)]
        public bool PressureSlopeColoring { get; set; } = true;

        [NinjaScriptProperty]
        [Display(Name = "HTF-only pressure gating", GroupName = "Pressure", Order = 4)]
        public bool HtfOnlyPressureGating { get; set; } = true;

        [Range(0.0, 1.0)]
        [NinjaScriptProperty]
        [Display(Name = "HTF Gate Cap (0..1)", GroupName = "Pressure", Order = 5)]
        public double HtfGateCap { get; set; } = 0.35;

        [NinjaScriptProperty]
        [Display(Name = "Confidence Text Mode", GroupName = "Pressure", Order = 6)]
        public StuUK_TPE_ConfidenceLabels ConfidenceTextMode { get; set; } = StuUK_TPE_ConfidenceLabels.ConfidenceOnly;

        // ───────── PACE / HISTORICAL NORMALISATION ─────────
        [NinjaScriptProperty]
        [Display(Name = "Use historical pace (speed+volume)", GroupName = "Pace", Order = 1)]
        public bool UseHistoricalPace { get; set; } = true;

        [Range(20, 2000)]
        [NinjaScriptProperty]
        [Display(Name = "Pace Lookback Bars", GroupName = "Pace", Order = 2)]
        public int PaceLookbackBars { get; set; } = 250;

        [Range(0.0, 1.0)]
        [NinjaScriptProperty]
        [Display(Name = "Pace Speed Weight (0..1)", GroupName = "Pace", Order = 3)]
        public double PaceSpeedWeight { get; set; } = 0.65;

        [Range(0.0, 2.0)]
        [NinjaScriptProperty]
        [Display(Name = "Slow threshold (z)", GroupName = "Pace", Order = 4)]
        public double SlowZ { get; set; } = -0.60;

        [Range(0.0, 2.0)]
        [NinjaScriptProperty]
        [Display(Name = "Fast threshold (z)", GroupName = "Pace", Order = 5)]
        public double FastZ { get; set; } = 0.60;

        // ───────── INTERNAL ─────────
        private DxTextFormat fmtState, fmtWhy, fmtDetails;
        private int lastStateFS = -1, lastWhyFS = -1, lastDetailsFS = -1;

        private double adrTicks = double.NaN;
        private double todayRangeTicks = 0.0;
        private double todayAdrPct = 0.0;

        private enum Advice { Buy, Sell, Neutral, Mixed }
        private Advice htfAdvice = Advice.Neutral;
        private string htfLabel = "HTF";

        private Advice adv15 = Advice.Neutral;
        private Advice adv60 = Advice.Neutral;
        private Advice adv240 = Advice.Neutral;
        private Advice advAlign = Advice.Neutral;

        private const int BIP_D1 = 1;
        private const int BIP_15 = 2;
        private const int BIP_60 = 3;
        private const int BIP_240 = 4;

        private Queue<double> q15, q60, q240;

        private string stateText = "STAND ASIDE";
        private string reasonText = "WHY: waiting";

        private bool isCounterTrend = false;
        private string counterTrendText = "COUNTER-TREND";

        // Gauge values (0..1)
        private float buyGauge = 0f;
        private float sellGauge = 0f;

        // Pressure
        private double pressureSigned = 0.0;       // -1..+1 (after gating)
        private double pressureSignedPrev = 0.0;   // for slope
        private double pressureEma = 0.0;          // smoothed
        private string pressureText = "PRESSURE: NEUTRAL 0%";

        // Pace
        private enum PaceState { Slow, Normal, Fast }
        private PaceState paceState = PaceState.Normal;
        private double paceScoreZ = 0.0;
        private string paceText = "PACE: NORMAL";

        private Queue<double> paceSpeedQ = new Queue<double>();
        private Queue<double> paceVolQ   = new Queue<double>();
        private double speedSum = 0, speedSumSq = 0;
        private double volSum = 0, volSumSq = 0;

        // One-shot alignment alert latch
        private bool alignmentAlertArmed = true;

        // UI state
        private bool panelCollapsed = false;

        private bool mouseHooked = false;
        private ChartControl hookedCc = null;
        private RectangleF lastToggleRect = new RectangleF(0, 0, 0, 0);
        private RectangleF lastTabRect = new RectangleF(0, 0, 0, 0);

        // Stable templates (for stable autosize)
        private const string TPL_STATE = "CONFIDENCE: LONG 100%";
        private const string TPL_WHY   = "WHY: HTF SELL overrides LTF";
        private const string TPL_D2    = "ADR 999% (min 999%)   HTF: SELL";
        private const string TPL_TIME  = "23:59:59 EST";
        private const string TPL_CT    = "COUNTER-TREND";
        private const string TPL_ALIGN = "15m 60m 240m ALIGN";
        private const string TPL_PRESS = "PRESSURE: BUY 100%";
        private const string TPL_PACE  = "PACE: SLOW (z -1.00)";

        protected override void OnStateChange()
        {
            if (State == State.SetDefaults)
            {
                Name = "StuUK – Traffic Light TPE";
                IsOverlay = true;
                Calculate = Calculate.OnBarClose;
                DisplayInDataBox = false;
                PaintPriceMarkers = false;
                IsSuspendedWhileInactive = true;
            }
            else if (State == State.Configure)
            {
                AddDataSeries(BarsPeriodType.Day, 1);
                AddDataSeries(BarsPeriodType.Minute, 15);
                AddDataSeries(BarsPeriodType.Minute, 60);
                AddDataSeries(BarsPeriodType.Minute, 240);
            }
            else if (State == State.DataLoaded)
            {
                q15 = new Queue<double>();
                q60 = new Queue<double>();
                q240 = new Queue<double>();
                BuildTextFormats();
            }
            else if (State == State.Terminated)
            {
                UnhookMouse();
                DisposeFormats();
            }
        }

        private void HookMouse(ChartControl cc)
        {
            if (mouseHooked || cc == null) return;
            try
            {
                cc.MouseDown += OnChartMouseDown;
                mouseHooked = true;
                hookedCc = cc;
            }
            catch { }
        }

        private void UnhookMouse()
        {
            try
            {
                if (mouseHooked && hookedCc != null)
                    hookedCc.MouseDown -= OnChartMouseDown;
            }
            catch { }
            mouseHooked = false;
            hookedCc = null;
        }

        private void OnChartMouseDown(object sender, MouseButtonEventArgs e)
        {
            try
            {
                if (e.ChangedButton != MouseButton.Left)
                    return;

                var cc = sender as ChartControl;
                if (cc == null) return;

                WpfPoint p = e.GetPosition(cc);
                float mx = (float)p.X;
                float my = (float)p.Y;

                if (panelCollapsed)
                {
                    if (mx >= lastTabRect.Left && mx <= lastTabRect.Right && my >= lastTabRect.Top && my <= lastTabRect.Bottom)
                    {
                        panelCollapsed = false;
                        cc.InvalidateVisual();
                        e.Handled = true;
                    }
                    return;
                }

                if (ShowToggleButton)
                {
                    if (mx >= lastToggleRect.Left && mx <= lastToggleRect.Right && my >= lastToggleRect.Top && my <= lastToggleRect.Bottom)
                    {
                        panelCollapsed = true;
                        cc.InvalidateVisual();
                        e.Handled = true;
                    }
                }
            }
            catch { }
        }

        private void DisposeFormats()
        {
            try { fmtState?.Dispose(); } catch { }
            try { fmtWhy?.Dispose(); } catch { }
            try { fmtDetails?.Dispose(); } catch { }
            fmtState = null; fmtWhy = null; fmtDetails = null;
            lastStateFS = lastWhyFS = lastDetailsFS = -1;
        }

        private void BuildTextFormats()
        {
            DisposeFormats();

            lastStateFS = StateFontSize;
            lastWhyFS = WhyFontSize;
            lastDetailsFS = DetailsFontSize;

            fmtState = new DxTextFormat(Core.Globals.DirectWriteFactory, "Segoe UI", (float)StateFontSize)
            {
                TextAlignment = SharpDX.DirectWrite.TextAlignment.Center,
                ParagraphAlignment = SharpDX.DirectWrite.ParagraphAlignment.Center
            };

            fmtWhy = new DxTextFormat(Core.Globals.DirectWriteFactory, "Segoe UI", (float)WhyFontSize)
            {
                TextAlignment = SharpDX.DirectWrite.TextAlignment.Center,
                ParagraphAlignment = SharpDX.DirectWrite.ParagraphAlignment.Center
            };

            fmtDetails = new DxTextFormat(Core.Globals.DirectWriteFactory, "Segoe UI", (float)DetailsFontSize)
            {
                TextAlignment = SharpDX.DirectWrite.TextAlignment.Center,
                ParagraphAlignment = SharpDX.DirectWrite.ParagraphAlignment.Center
            };
        }

        private void EnsureTextFormatsUpToDate()
        {
            if (fmtState == null || fmtWhy == null || fmtDetails == null)
            {
                BuildTextFormats();
                return;
            }
            if (lastStateFS != StateFontSize || lastWhyFS != WhyFontSize || lastDetailsFS != DetailsFontSize)
                BuildTextFormats();
        }

        protected override void OnBarUpdate()
        {
            if (BarsInProgress == BIP_D1) { UpdateAdrContext(); return; }
            if (BarsInProgress == BIP_15)  { adv15  = UpdateTfAdvice(BIP_15,  q15);  return; }
            if (BarsInProgress == BIP_60)  { adv60  = UpdateTfAdvice(BIP_60,  q60);  return; }
            if (BarsInProgress == BIP_240) { adv240 = UpdateTfAdvice(BIP_240, q240); return; }

            if (BarsInProgress != 0) return;

            UpdateAlignmentState();
            UpdateHtfFromMapping();

            EvaluateTrafficLightSimple();
            HarmonizeWithHtf();

            UpdateHistoricalPace();
            UpdatePressureAndGauge();

            UpdateAlignmentOneShotAlert();
        }

        private void UpdateAdrContext()
        {
            if (CurrentBars[BIP_D1] < AdrDays + 2)
                return;

            int look = Math.Min(AdrDays, CurrentBars[BIP_D1] - 1);
            double sum = 0.0;
            int n = 0;

            for (int i = 1; i <= look; i++)
            {
                double r = Highs[BIP_D1][i] - Lows[BIP_D1][i];
                if (r > 0) { sum += r; n++; }
            }

            if (n > 0)
                adrTicks = (sum / n) / TickSize;

            double todayR = Highs[BIP_D1][0] - Lows[BIP_D1][0];
            todayRangeTicks = todayR / TickSize;

            if (!double.IsNaN(adrTicks) && adrTicks > 0.0)
                todayAdrPct = 100.0 * (todayRangeTicks / adrTicks);
            else
                todayAdrPct = 0.0;
        }

        private Advice UpdateTfAdvice(int bip, Queue<double> q)
        {
            if (CurrentBars[bip] < 1)
                return Advice.Neutral;

            double bodyTicks = (Closes[bip][0] - Opens[bip][0]) / TickSize;

            int n = Math.Max(1, AlignSmoothBars);
            q.Enqueue(bodyTicks);
            while (q.Count > n)
                q.Dequeue();

            double avg = 0.0;
            foreach (var v in q) avg += v;
            avg /= Math.Max(1, q.Count);

            double thr = Math.Max(0, AlignNeutralTicks);

            if (avg > thr) return Advice.Buy;
            if (avg < -thr) return Advice.Sell;
            return Advice.Neutral;
        }

        private void UpdateAlignmentState()
        {
            if (adv15 == Advice.Neutral && adv60 == Advice.Neutral && adv240 == Advice.Neutral)
                advAlign = Advice.Neutral;
            else if (adv15 == Advice.Buy && adv60 == Advice.Buy && adv240 == Advice.Buy)
                advAlign = Advice.Buy;
            else if (adv15 == Advice.Sell && adv60 == Advice.Sell && adv240 == Advice.Sell)
                advAlign = Advice.Sell;
            else
                advAlign = Advice.Mixed;
        }

        private int ResolveHtfMinutes()
        {
            if (!AutoHtfMapping && HtfMinutesOverride > 0)
                return HtfMinutesOverride;

            if (HtfMinutesOverride > 0)
                return HtfMinutesOverride;

            if (!AutoHtfMapping)
                return 0;

            try
            {
                if (BarsPeriod != null && BarsPeriod.BarsPeriodType == BarsPeriodType.Minute)
                {
                    int m = BarsPeriod.Value;
                    if (m <= 1)  return 15;
                    if (m <= 5)  return 60;
                    if (m <= 15) return 240;
                    return 1440;
                }
            }
            catch { }

            return 15;
        }

        private void UpdateHtfFromMapping()
        {
            int htfMin = ResolveHtfMinutes();

            if (htfMin == 15)  { htfAdvice = adv15;  htfLabel = "15m";  }
            else if (htfMin == 60)  { htfAdvice = adv60;  htfLabel = "60m";  }
            else if (htfMin == 240) { htfAdvice = adv240; htfLabel = "240m"; }
            else if (htfMin >= 1440) { htfAdvice = Advice.Neutral; htfLabel = "D1"; }
            else { htfAdvice = adv60; htfLabel = "60m"; }
        }

        private void EvaluateTrafficLightSimple()
        {
            isCounterTrend = false;

            if (todayAdrPct < Math.Max(0.0, MinAdrPct))
            {
                stateText = "STAND ASIDE";
                reasonText = "WHY: ADR too low";
                return;
            }

            double body = Close[0] - Open[0];
            double z = TickSize * 1;

            if (body > z)
            {
                stateText = "BUY";
                reasonText = "WHY: LTF up";
            }
            else if (body < -z)
            {
                stateText = "SELL";
                reasonText = "WHY: LTF down";
            }
            else
            {
                stateText = "STAND ASIDE";
                reasonText = "WHY: Neutral LTF";
            }
        }

        private void HarmonizeWithHtf()
        {
            if (!HtfOverridesWhy)
                return;

            if (htfAdvice == Advice.Neutral || htfAdvice == Advice.Mixed)
                return;

            bool ltfBuy = stateText == "BUY";
            bool ltfSell = stateText == "SELL";

            bool conflict = (ltfBuy && htfAdvice == Advice.Sell) || (ltfSell && htfAdvice == Advice.Buy);

            if (!conflict)
            {
                if (stateText != "STAND ASIDE")
                    reasonText = "WHY: LTF aligned with HTF";
                return;
            }

            if (HtfConflictMode == StuUK_TPE_HtfConflictMode.ForceStandAside)
            {
                stateText = "STAND ASIDE";
                reasonText = (htfAdvice == Advice.Buy) ? "WHY: HTF BUY overrides LTF" : "WHY: HTF SELL overrides LTF";
                isCounterTrend = false;
            }
            else
            {
                isCounterTrend = true;
                reasonText = (htfAdvice == Advice.Buy) ? "WHY: HTF BUY overrides LTF" : "WHY: HTF SELL overrides LTF";
            }
        }

        private void UpdateHistoricalPace()
        {
            if (!UseHistoricalPace || CurrentBar < 5)
            {
                paceState = PaceState.Normal;
                paceScoreZ = 0;
                paceText = "PACE: NORMAL";
                return;
            }

            // Speed proxy: tick movement per bar (absolute body + wick range bias)
            double rangeTicks = (High[0] - Low[0]) / TickSize;
            double bodyTicksAbs = Math.Abs((Close[0] - Open[0]) / TickSize);
            double speed = Math.Max(bodyTicksAbs, 0.35 * rangeTicks);

            // Volume proxy: raw bar volume
            double vol = 0;
            try { vol = Volume[0]; } catch { vol = 0; }

            PushPaceSample(speed, vol);

            // Need enough samples for meaningful z
            int n = paceSpeedQ.Count;
            if (n < Math.Min(30, PaceLookbackBars / 2))
            {
                paceState = PaceState.Normal;
                paceScoreZ = 0;
                paceText = "PACE: BUILDING";
                return;
            }

            double speedMean = speedSum / n;
            double volMean   = volSum / n;

            double speedVar = Math.Max(1e-9, (speedSumSq / n) - (speedMean * speedMean));
            double volVar   = Math.Max(1e-9, (volSumSq / n) - (volMean * volMean));

            double speedStd = Math.Sqrt(speedVar);
            double volStd   = Math.Sqrt(volVar);

            double speedZ = (speed - speedMean) / speedStd;
            double volZ   = (vol - volMean) / volStd;

            double w = Math.Max(0.0, Math.Min(1.0, PaceSpeedWeight));
            paceScoreZ = (w * speedZ) + ((1.0 - w) * volZ);

            if (paceScoreZ <= -Math.Abs(SlowZ))
                paceState = PaceState.Slow;
            else if (paceScoreZ >= Math.Abs(FastZ))
                paceState = PaceState.Fast;
            else
                paceState = PaceState.Normal;

            paceText = "PACE: " + (paceState == PaceState.Slow ? "SLOW" : (paceState == PaceState.Fast ? "FAST" : "NORMAL")) +
                       string.Format(" (z {0:+0.00;-0.00;0.00})", paceScoreZ);
        }

        private void PushPaceSample(double speed, double vol)
        {
            // Speed
            paceSpeedQ.Enqueue(speed);
            speedSum += speed;
            speedSumSq += speed * speed;
            // Volume
            paceVolQ.Enqueue(vol);
            volSum += vol;
            volSumSq += vol * vol;

            int maxN = Math.Max(20, PaceLookbackBars);

            while (paceSpeedQ.Count > maxN)
            {
                double old = paceSpeedQ.Dequeue();
                speedSum -= old;
                speedSumSq -= old * old;
            }
            while (paceVolQ.Count > maxN)
            {
                double old = paceVolQ.Dequeue();
                volSum -= old;
                volSumSq -= old * old;
            }
        }

        private void UpdatePressureAndGauge()
        {
            // base signed pressure from LTF direction proxy (body ticks)
            double bodyTicks = (Close[0] - Open[0]) / TickSize;
            double sens = Math.Max(1, GaugeSensitivityTicks);
            double raw = bodyTicks / sens;
            raw = Math.Max(-1.0, Math.Min(1.0, raw));

            // Smoothed vs Instant
            double p = raw;
            if (PressureMode == StuUK_TPE_PressureMode.Smoothed)
            {
                int n = Math.Max(1, PressureSmoothBars);
                double alpha = 2.0 / (n + 1.0);
                pressureEma = pressureEma + alpha * (raw - pressureEma);
                p = pressureEma;
            }
            else
            {
                pressureEma = raw;
                p = raw;
            }

            // HTF-only pressure gating (uses HTF direction only; neutral HTF caps pressure; conflicts zero)
            if (HtfOnlyPressureGating)
            {
                bool pBuy = p > 0;
                bool pSell = p < 0;

                bool htfBuy = htfAdvice == Advice.Buy;
                bool htfSell = htfAdvice == Advice.Sell;

                bool conflict = (pBuy && htfSell) || (pSell && htfBuy);
                if (conflict)
                {
                    p = 0.0;
                }
                else if (htfAdvice == Advice.Neutral || htfAdvice == Advice.Mixed)
                {
                    double cap = Math.Max(0.0, Math.Min(1.0, HtfGateCap));
                    p = Math.Max(-cap, Math.Min(cap, p));
                }
            }

            // Pace dampening: if market is slow, reduce pressure magnitude
            if (UseHistoricalPace && paceState == PaceState.Slow)
                p *= 0.55;
            else if (UseHistoricalPace && paceState == PaceState.Fast)
                p *= 1.05;

            p = Math.Max(-1.0, Math.Min(1.0, p));
            pressureSignedPrev = pressureSigned;
            pressureSigned = p;

            // Gauge fill
            buyGauge = 0f; sellGauge = 0f;
            if (p > 0) buyGauge = (float)Math.Abs(p);
            else if (p < 0) sellGauge = (float)Math.Abs(p);
            else { buyGauge = 0.08f; sellGauge = 0.08f; }

            // Texts
            int pct = (int)Math.Round(100.0 * Math.Abs(p));
            string dir = p > 0 ? "BUY" : (p < 0 ? "SELL" : "NEUTRAL");
            pressureText = "PRESSURE: " + dir + " " + pct.ToString() + "%";

            // Confidence label replaces big state
            if (ConfidenceTextMode == StuUK_TPE_ConfidenceLabels.ConfidenceOnly)
            {
                if (pct < 12)
                    stateText = "CONFIDENCE: LOW";
                else
                    stateText = "CONFIDENCE: " + (p > 0 ? "LONG " : "SHORT ") + pct.ToString() + "%";
            }
            else
            {
                // keep classic stateText logic, but damp flip-flopping by using pressure sign
                if (pct < 12) stateText = "STAND ASIDE";
                else stateText = (p > 0 ? "BUY" : "SELL");
            }
        }

        private void UpdateAlignmentOneShotAlert()
        {
            bool adrOk = todayAdrPct >= Math.Max(0.0, MinAdrPct);

            bool pBuy = pressureSigned > 0.12;
            bool pSell = pressureSigned < -0.12;

            bool htfOkBuy = (htfAdvice == Advice.Buy);
            bool htfOkSell = (htfAdvice == Advice.Sell);

            bool alignBuy = (adv15 == Advice.Buy && adv240 == Advice.Buy);
            bool alignSell = (adv15 == Advice.Sell && adv240 == Advice.Sell);

            bool triggerBuy = adrOk && pBuy && htfOkBuy && alignBuy;
            bool triggerSell = adrOk && pSell && htfOkSell && alignSell;

            bool trigger = triggerBuy || triggerSell;

            if (trigger && alignmentAlertArmed)
            {
                string dir = triggerBuy ? "BUY" : "SELL";
                string msg = "TPE ALIGN: " + dir + " | 15m+240m aligned | HTF " + htfLabel + " confirms | ADR OK";
                try
                {
                    Alert("StuUKTPEAlign_" + CurrentBar.ToString(), Priority.Medium, msg, "Alert4.wav", 10, null, null);
                }
                catch { }
                alignmentAlertArmed = false;
            }

            if (!trigger)
                alignmentAlertArmed = true;
        }

        private float MeasureTextWidth(string s, DxTextFormat fmt)
        {
            if (string.IsNullOrEmpty(s) || fmt == null) return 0f;

            DxTextLayout tl = null;
            try
            {
                tl = new DxTextLayout(Core.Globals.DirectWriteFactory, s, fmt, 2000f, 2000f);
                return tl.Metrics.WidthIncludingTrailingWhitespace;
            }
            catch { return 0f; }
            finally { try { tl?.Dispose(); } catch { } }
        }

        private DateTime GetEstNow(out string tzLabel)
        {
            tzLabel = "EST";
            DateTime utc = DateTime.UtcNow;

            try
            {
                var tz = TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");
                var local = TimeZoneInfo.ConvertTimeFromUtc(utc, tz);
                tzLabel = local.IsDaylightSavingTime() ? "EDT" : "EST";
                return local;
            }
            catch
            {
                tzLabel = "EST";
                return utc;
            }
        }

        private void DrawAnalogClock(RectangleF area, DxBrush edge, DxBrush tick, DxBrush hand, DxBrush secondHand, DxBrush fill, DateTime t)
        {
            float size = Math.Min(area.Width, area.Height);
            float r = size * 0.5f;
            Vector2 c = new Vector2(area.X + r, area.Y + r);

            RenderTarget.FillEllipse(new DxEllipse(c, r, r), fill);
            RenderTarget.DrawEllipse(new DxEllipse(c, r, r), edge, 1.3f);

            for (int i = 0; i < 60; i++)
            {
                bool major = (i % 5 == 0);
                float a = (float)((i * 6.0 - 90.0) * Math.PI / 180.0);

                float inner = r * (major ? 0.74f : 0.83f);
                float outer = r * 0.96f;

                Vector2 p1 = new Vector2(c.X + (float)Math.Cos(a) * inner, c.Y + (float)Math.Sin(a) * inner);
                Vector2 p2 = new Vector2(c.X + (float)Math.Cos(a) * outer, c.Y + (float)Math.Sin(a) * outer);

                RenderTarget.DrawLine(p1, p2, tick, major ? 1.8f : 1.0f);
            }

            int hh = t.Hour % 12;
            int mm = t.Minute;
            int ss = t.Second;

            double hourFrac = hh + (mm / 60.0) + (ss / 3600.0);
            double minFrac = mm + (ss / 60.0);

            float aH = (float)((hourFrac * 30.0 - 90.0) * Math.PI / 180.0);
            float aM = (float)((minFrac * 6.0 - 90.0) * Math.PI / 180.0);
            float aS = (float)((ss * 6.0 - 90.0) * Math.PI / 180.0);

            Vector2 hEnd = new Vector2(c.X + (float)Math.Cos(aH) * (r * 0.55f), c.Y + (float)Math.Sin(aH) * (r * 0.55f));
            Vector2 mEnd = new Vector2(c.X + (float)Math.Cos(aM) * (r * 0.74f), c.Y + (float)Math.Sin(aM) * (r * 0.74f));
            Vector2 sEnd = new Vector2(c.X + (float)Math.Cos(aS) * (r * 0.86f), c.Y + (float)Math.Sin(aS) * (r * 0.86f));

            RenderTarget.DrawLine(c, hEnd, hand, 2.8f);
            RenderTarget.DrawLine(c, mEnd, hand, 2.1f);
            RenderTarget.DrawLine(c, sEnd, secondHand, 1.6f);

            RenderTarget.FillEllipse(new DxEllipse(c, 3.0f, 3.0f), edge);
        }

        private Color4 AdviceToDot(Advice a)
        {
            if (a == Advice.Buy) return new Color4(0.00f, 0.65f, 0.00f, 0.95f);
            if (a == Advice.Sell) return new Color4(0.80f, 0.00f, 0.00f, 0.95f);
            if (a == Advice.Mixed) return new Color4(0.90f, 0.65f, 0.05f, 0.95f);
            return new Color4(0.55f, 0.55f, 0.55f, 0.95f);
        }

        // Pressure slope => line colour hint (green up slope, red down slope, grey flat)
        private Color4 PressureSlopeColor()
        {
            if (!PressureSlopeColoring) return new Color4(0f, 0f, 0f, 0.98f);
            double d = pressureSigned - pressureSignedPrev;
            if (d > 0.02) return new Color4(0.05f, 0.55f, 0.10f, 0.98f);
            if (d < -0.02) return new Color4(0.80f, 0.05f, 0.05f, 0.98f);
            return new Color4(0.35f, 0.35f, 0.35f, 0.98f);
        }

        // Small pill with a label + dot.
        private float DrawTfPill(float x, float y, string label, Color4 dotColor, DxBrush edge, DxBrush textBrush)
        {
            float dotR = 6f;

            float labelW = 22f;
            try
            {
                using (var tl = new DxTextLayout(Core.Globals.DirectWriteFactory, label, fmtDetails, 2000f, 2000f))
                    labelW = tl.Metrics.WidthIncludingTrailingWhitespace;
            }
            catch { }

            float pillW = labelW + (dotR * 2f) + 6f + 14f;
            float pillH = 20f;

            var rr = new RoundedRectangle
            {
                Rect = new RectangleF(x, y, pillW, pillH),
                RadiusX = 8f,
                RadiusY = 8f
            };

            RenderTarget.DrawRoundedRectangle(rr, edge, 1.0f);

            RectangleF rText = new RectangleF(x + 8f, y, pillW - 28f, pillH);
            var oldAlign = fmtDetails.TextAlignment;
            fmtDetails.TextAlignment = SharpDX.DirectWrite.TextAlignment.Leading;
            RenderTarget.DrawText(label, fmtDetails, rText, textBrush);
            fmtDetails.TextAlignment = oldAlign;

            float cx = x + pillW - 8f - dotR;
            float cy = y + pillH * 0.5f;
            using (var bDot = new DxBrush(RenderTarget, dotColor))
                RenderTarget.FillEllipse(new DxEllipse(new Vector2(cx, cy), dotR, dotR), bDot);

            RenderTarget.DrawEllipse(new DxEllipse(new Vector2(cx, cy), dotR, dotR), edge, 1.0f);

            return pillW;
        }

        private Color4 BuySegColor(int i, int seg)
        {
            float a = 0.35f + (0.55f * (i / (float)seg));
            if (i <= 2) return new Color4(0.35f, 0.35f, 0.35f, a);
            if (i <= 4) return new Color4(0.90f, 0.65f, 0.05f, a);
            return new Color4(0.05f, 0.65f, 0.10f, a);
        }

        private Color4 SellSegColor(int i, int seg)
        {
            float a = 0.35f + (0.55f * (i / (float)seg));
            if (i <= 2) return new Color4(0.35f, 0.35f, 0.35f, a);
            if (i <= 4) return new Color4(0.90f, 0.65f, 0.05f, a);
            return new Color4(0.80f, 0.05f, 0.05f, a);
        }

        private void DrawGauge(RectangleF bounds, DxBrush edge, DxBrush text)
        {
            RenderTarget.DrawRectangle(bounds, edge, 1.0f);

            float midY = bounds.Y + bounds.Height * 0.5f;
            RenderTarget.DrawLine(new Vector2(bounds.X, midY), new Vector2(bounds.Right, midY), edge, 1.0f);

            float markX = bounds.Right + 4f;
            RectangleF rPlus = new RectangleF(markX, bounds.Y - 1f, 14f, 14f);
            RectangleF rMinus = new RectangleF(markX, bounds.Bottom - 14f, 14f, 14f);
            RenderTarget.DrawText("+", fmtDetails, rPlus, text);
            RenderTarget.DrawText("-", fmtDetails, rMinus, text);

            int seg = Math.Max(3, Math.Min(7, GaugeBandsPerSide));
            float gapPx = 1.5f;
            float inset = 1.0f;
            float segW = bounds.Width - 2f * inset;

            var unlitColor = new Color4(0f, 0f, 0f, 0.08f);

            int buyLit = (int)Math.Round(Math.Max(0f, Math.Min(1f, buyGauge)) * seg);
            int sellLit = (int)Math.Round(Math.Max(0f, Math.Min(1f, sellGauge)) * seg);

            float topAvail = (midY - bounds.Y) - (gapPx * (seg + 1));
            float botAvail = (bounds.Bottom - midY) - (gapPx * (seg + 1));
            float segHtop = Math.Max(2f, topAvail / seg);
            float segHbot = Math.Max(2f, botAvail / seg);

            using (var unlit = new DxBrush(RenderTarget, unlitColor))
            {
                for (int i = 1; i <= seg; i++)
                {
                    float y = midY - gapPx - (i * (segHtop + gapPx));
                    var r = new RectangleF(bounds.X + inset, y, segW, segHtop);
                    RenderTarget.FillRectangle(r, unlit);

                    if (i <= buyLit)
                        using (var b = new DxBrush(RenderTarget, BuySegColor(i, seg)))
                            RenderTarget.FillRectangle(r, b);

                    RenderTarget.DrawRectangle(r, edge, 0.8f);
                }

                for (int i = 1; i <= seg; i++)
                {
                    float y = midY + gapPx + ((i - 1) * (segHbot + gapPx));
                    var r = new RectangleF(bounds.X + inset, y, segW, segHbot);
                    RenderTarget.FillRectangle(r, unlit);

                    if (i <= sellLit)
                        using (var b = new DxBrush(RenderTarget, SellSegColor(i, seg)))
                            RenderTarget.FillRectangle(r, b);

                    RenderTarget.DrawRectangle(r, edge, 0.8f);
                }
            }

            if (GaugeShowNumericPct)
            {
                int pct = (int)Math.Round(100.0 * Math.Abs(pressureSigned));
                string s = (pressureSigned > 0 ? "+" : (pressureSigned < 0 ? "-" : "")) + pct.ToString() + "%";
                RectangleF rPct = new RectangleF(bounds.X, midY - 9f, bounds.Width, 18f);
                RenderTarget.DrawText(s, fmtDetails, rPct, text);
            }

            if (GaugeShowSideLabels)
            {
                float labelX = bounds.Right + 18f;
                float labelW = 44f;
                RectangleF rBuy = new RectangleF(labelX, bounds.Y + 6f, labelW, 16f);
                RectangleF rSell = new RectangleF(labelX, bounds.Bottom - 22f, labelW, 16f);
                RenderTarget.DrawText("BUY", fmtDetails, rBuy, text);
                RenderTarget.DrawText("SELL", fmtDetails, rSell, text);
            }
        }

        protected override void OnRender(ChartControl cc, ChartScale cs)
        {
            if (RenderTarget == null || cs == null || cs.ChartPanel == null)
                return;

            HookMouse(cc);
            EnsureTextFormatsUpToDate();
            if (fmtState == null || fmtWhy == null || fmtDetails == null)
                return;

            // neutral plate + black text
            Color4 plateFill = new Color4(0f, 0f, 0f, 0.10f);
            Color4 plateEdge = new Color4(0f, 0f, 0f, 0.22f);
            Color4 textCol = new Color4(0f, 0f, 0f, 0.98f);

            Color4 ctCol = new Color4(0.65f, 0.45f, 0.00f, 0.98f);
            Color4 pressCol = PressureSlopeColor();

            DxBrush bFill = null, bEdge = null, bText = null, bCt = null, bPress = null;
            DxBrush bClockFill = null, bClockTick = null, bClockSecond = null;

            try
            {
                bFill = new DxBrush(RenderTarget, plateFill);
                bEdge = new DxBrush(RenderTarget, plateEdge);
                bText = new DxBrush(RenderTarget, textCol);
                bCt = new DxBrush(RenderTarget, ctCol);
                bPress = new DxBrush(RenderTarget, pressCol);

                bClockFill = new DxBrush(RenderTarget, new Color4(1f, 1f, 1f, 0.55f));
                bClockTick = new DxBrush(RenderTarget, new Color4(0f, 0f, 0f, 0.55f));
                bClockSecond = new DxBrush(RenderTarget, new Color4(0.75f, 0.10f, 0.10f, 0.85f));

                string tz;
                DateTime estNow = GetEstNow(out tz);
                string digital = estNow.ToString("HH:mm:ss") + " " + tz;

                string htfText = "HTF: " + (htfAdvice == Advice.Buy ? "BUY" : (htfAdvice == Advice.Sell ? "SELL" : (htfAdvice == Advice.Mixed ? "MIX" : "NEUTRAL")));
                string lineD2 = string.Format("ADR {0:0}% (min {1:0}%)   {2}", todayAdrPct, MinAdrPct, htfText);

                float pad = Math.Max(6f, InnerPaddingPx);
                float lineGap = 6f;

                float gaugeReserve = ShowGauge ? (GaugeWidthPx + 18f + (GaugeShowSideLabels ? 48f : 0f)) : 0f;

                float w = PanelWidth;
                float h = PanelHeight;

                if (AutoSizePanel)
                {
                    float maxLineW = 0f;

                    if (AutoSizeStable)
                    {
                        maxLineW = Math.Max(maxLineW, MeasureTextWidth(TPL_STATE, fmtState));
                        maxLineW = Math.Max(maxLineW, MeasureTextWidth(TPL_WHY, fmtWhy));
                        maxLineW = Math.Max(maxLineW, MeasureTextWidth(TPL_PRESS, fmtDetails));
                        maxLineW = Math.Max(maxLineW, MeasureTextWidth(TPL_PACE, fmtDetails));
                        if (ShowClock && ShowDigitalTime) maxLineW = Math.Max(maxLineW, MeasureTextWidth(TPL_TIME, fmtDetails));
                        if (ShowDetails) maxLineW = Math.Max(maxLineW, MeasureTextWidth(TPL_D2, fmtDetails));
                        if (ShowAlignmentLights) maxLineW = Math.Max(maxLineW, MeasureTextWidth(TPL_ALIGN, fmtDetails));
                        if (isCounterTrend) maxLineW = Math.Max(maxLineW, MeasureTextWidth(TPL_CT, fmtDetails));
                    }
                    else
                    {
                        maxLineW = Math.Max(maxLineW, MeasureTextWidth(stateText, fmtState));
                        maxLineW = Math.Max(maxLineW, MeasureTextWidth(reasonText, fmtWhy));
                        maxLineW = Math.Max(maxLineW, MeasureTextWidth(pressureText, fmtDetails));
                        maxLineW = Math.Max(maxLineW, MeasureTextWidth(paceText, fmtDetails));
                        if (ShowClock && ShowDigitalTime) maxLineW = Math.Max(maxLineW, MeasureTextWidth(digital, fmtDetails));
                        if (ShowAlignmentLights) maxLineW = Math.Max(maxLineW, MeasureTextWidth("15m 60m 240m ALIGN", fmtDetails));
                        if (ShowDetails) maxLineW = Math.Max(maxLineW, MeasureTextWidth(lineD2, fmtDetails));
                        if (isCounterTrend) maxLineW = Math.Max(maxLineW, MeasureTextWidth(counterTrendText, fmtDetails));
                    }

                    float clockMinW = ShowClock ? (ClockSizePx + 24f) : 0f;
                    w = Math.Max(clockMinW, maxLineW + (pad * 2f) + 16f + gaugeReserve);
                    w = Math.Min(Math.Max(300f, w), AutoMaxWidth);

                    float clockBlock = 0f;
                    if (ShowClock)
                    {
                        clockBlock = ClockSizePx + 4f;
                        if (ShowDigitalTime) clockBlock += (DetailsFontSize * 1.9f) + 6f;
                        clockBlock += 2f;
                    }
                    else clockBlock = 10f;

                    float alignBlock = ShowAlignmentLights ? (22f + lineGap) : 0f;
                    float paceBlock = (DetailsFontSize * 1.6f) + lineGap;
                    float pressBlock = (DetailsFontSize * 1.6f) + lineGap;
                    float stateBlock = (StateFontSize * 2.0f) + lineGap;
                    float ctBlock = (isCounterTrend && HtfConflictMode == StuUK_TPE_HtfConflictMode.KeepStateAddCounterTrend) ? (DetailsFontSize * 1.6f + lineGap) : 0f;
                    float whyBlock = (WhyFontSize * 1.9f) + lineGap;
                    float detailsBlock = ShowDetails ? (DetailsFontSize * 2.0f + lineGap) : 0f;

                    h = clockBlock + alignBlock + paceBlock + pressBlock + stateBlock + ctBlock + whyBlock + detailsBlock + (pad * 2f) + lineGap;
                    h = Math.Min(Math.Max(290f, h), AutoMaxHeight);
                }

                float stackOffset = PanelStackIndex * (h + StackSpacingPx);

                float x, y;
                int a = AnchorIndex; if (a < 0) a = 0; if (a > 3) a = 3;

                if (a == 1) { x = (float)cs.ChartPanel.X + MarginPx; y = (float)cs.ChartPanel.Y + MarginPx + stackOffset; }
                else if (a == 3) { x = (float)cs.ChartPanel.X + MarginPx; y = (float)(cs.ChartPanel.Y + cs.ChartPanel.H - h - MarginPx - stackOffset); }
                else if (a == 2) { x = (float)(cs.ChartPanel.X + cs.ChartPanel.W - w - MarginPx); y = (float)(cs.ChartPanel.Y + cs.ChartPanel.H - h - MarginPx - stackOffset); }
                else { x = (float)(cs.ChartPanel.X + cs.ChartPanel.W - w - MarginPx); y = (float)cs.ChartPanel.Y + MarginPx + stackOffset; }

                RectangleF rect = new RectangleF(x, y, w, h);

                if (panelCollapsed)
                {
                    RectangleF tab = new RectangleF(rect.Right - 54f, rect.Top, 54f, 24f);
                    lastTabRect = tab;

                    var rrTab = new RoundedRectangle { Rect = tab, RadiusX = 8f, RadiusY = 8f };
                    RenderTarget.FillRoundedRectangle(rrTab, bFill);
                    RenderTarget.DrawRoundedRectangle(rrTab, bEdge, 1.2f);
                    RenderTarget.DrawText("TPE", fmtDetails, tab, bText);
                    return;
                }

                int rad = CornerRadiusPx; if (rad < 0) rad = 0; if (rad > 18) rad = 18;
                if (rad > 0)
                {
                    var rr = new RoundedRectangle { Rect = rect, RadiusX = rad, RadiusY = rad };
                    RenderTarget.FillRoundedRectangle(rr, bFill);
                    RenderTarget.DrawRoundedRectangle(rr, bEdge, 1.2f);
                }
                else
                {
                    RenderTarget.FillRectangle(rect, bFill);
                    RenderTarget.DrawRectangle(rect, bEdge, 1.2f);
                }

                if (ShowToggleButton)
                {
                    float btn = 18f;
                    lastToggleRect = new RectangleF(rect.Right - btn - 8f, rect.Top + 8f, btn, btn);
                    var rrBtn = new RoundedRectangle { Rect = lastToggleRect, RadiusX = 4f, RadiusY = 4f };
                    RenderTarget.DrawRoundedRectangle(rrBtn, bEdge, 1.2f);
                    RenderTarget.DrawLine(
                        new Vector2(lastToggleRect.Left + 4f, lastToggleRect.Top + btn * 0.5f),
                        new Vector2(lastToggleRect.Right - 4f, lastToggleRect.Top + btn * 0.5f),
                        bText, 1.8f
                    );
                }
                else lastToggleRect = new RectangleF(0, 0, 0, 0);

                RectangleF inner = new RectangleF(rect.X + pad, rect.Y + pad, rect.Width - 2f * pad, rect.Height - 2f * pad);

                float contentLeft = inner.X;
                if (ShowGauge)
                {
                    float gw = Math.Max(8f, GaugeWidthPx);
                    float gh = inner.Height - 12f;
                    RectangleF gRect = new RectangleF(inner.X, inner.Y + 6f, gw, gh);
                    DrawGauge(gRect, bEdge, bText);
                    contentLeft = gRect.Right + 18f + (GaugeShowSideLabels ? 48f : 0f);
                }

                RectangleF content = new RectangleF(contentLeft, inner.Y, inner.Right - contentLeft, inner.Height);
                float yCursor = content.Y;

                if (ShowClock)
                {
                    float clockSize = Math.Max(36, ClockSizePx);
                    float clockX = content.X + (content.Width - clockSize) * 0.5f;
                    float clockY = content.Y + 2f;
                    RectangleF clockArea = new RectangleF(clockX, clockY, clockSize, clockSize);

                    DrawAnalogClock(clockArea, bEdge, bClockTick, bText, bClockSecond, bClockFill, estNow);
                    yCursor = clockY + clockSize + 4f;

                    if (ShowDigitalTime)
                    {
                        float rowH = DetailsFontSize * 1.9f;
                        RectangleF rTime = new RectangleF(content.X, yCursor, content.Width, rowH);
                        RenderTarget.DrawText(digital, fmtDetails, rTime, bText);
                        yCursor += rowH + lineGap;
                    }
                    else yCursor += lineGap;
                }
                else yCursor += 8f;

                if (ShowAlignmentLights)
                {
                    float pillY = yCursor;
                    float pillX = content.X;

                    float w15 = DrawTfPill(pillX, pillY, "15m", AdviceToDot(adv15), bEdge, bText);
                    pillX += w15 + 8f;

                    float w60 = DrawTfPill(pillX, pillY, "60m", AdviceToDot(adv60), bEdge, bText);
                    pillX += w60 + 8f;

                    float w240 = DrawTfPill(pillX, pillY, "240m", AdviceToDot(adv240), bEdge, bText);
                    pillX += w240 + 8f;

                    if (ShowOverallAlignment)
                        DrawTfPill(pillX, pillY, "ALIGN", AdviceToDot(advAlign), bEdge, bText);

                    yCursor += 22f + lineGap;
                }

                // Pace (slow/normal/fast) - shows the "0300 EST is slow" condition
                if (UseHistoricalPace)
                {
                    RectangleF rPace = new RectangleF(content.X, yCursor, content.Width, DetailsFontSize * 1.6f);
                    RenderTarget.DrawText(paceText, fmtDetails, rPace, bText);
                    yCursor += DetailsFontSize * 1.45f + lineGap;
                }

                // Pressure line (slope coloured)
                RectangleF rPress = new RectangleF(content.X, yCursor, content.Width, DetailsFontSize * 1.6f);
                RenderTarget.DrawText(pressureText, fmtDetails, rPress, bPress);
                yCursor += DetailsFontSize * 1.45f + lineGap;

                // State (confidence or buy/sell)
                RectangleF rState = new RectangleF(content.X, yCursor, content.Width, StateFontSize * 2.0f);
                RenderTarget.DrawText(stateText, fmtState, rState, bText);
                yCursor += StateFontSize * 1.75f + lineGap;

                if (isCounterTrend && HtfConflictMode == StuUK_TPE_HtfConflictMode.KeepStateAddCounterTrend)
                {
                    RectangleF rCt = new RectangleF(content.X, yCursor, content.Width, DetailsFontSize * 1.6f);
                    RenderTarget.DrawText(counterTrendText, fmtDetails, rCt, bCt);
                    yCursor += DetailsFontSize * 1.40f + lineGap;
                }

                RectangleF rWhy = new RectangleF(content.X, yCursor, content.Width, WhyFontSize * 1.9f);
                RenderTarget.DrawText(reasonText, fmtWhy, rWhy, bText);
                yCursor += WhyFontSize * 1.85f + lineGap;

                if (ShowDetails)
                {
                    RectangleF rD2 = new RectangleF(content.X, yCursor, content.Width, DetailsFontSize * 2.0f);
                    RenderTarget.DrawText(lineD2, fmtDetails, rD2, bText);
                }
            }
            finally
            {
                try { bFill?.Dispose(); } catch { }
                try { bEdge?.Dispose(); } catch { }
                try { bText?.Dispose(); } catch { }
                try { bCt?.Dispose(); } catch { }
                try { bPress?.Dispose(); } catch { }
                try { bClockFill?.Dispose(); } catch { }
                try { bClockTick?.Dispose(); } catch { }
                try { bClockSecond?.Dispose(); } catch { }
            }
        }
    }
}
