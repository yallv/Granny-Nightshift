public sealed partial class Nightshift
{
    void DancePage(Draw d)
    {
        float gap = Math.Clamp((H - 655) * .14f, 0, 60);
        float y = 151;
        float w = (span - 4 * 8) / 5;
        float rh = 44 + gap * .22f;
        d.Label("ВЫБЕРИТЕ ТАНЕЦ", left, y + 9);
        d.T("Нажмите на название, чтобы включить повтор", left + 190, y + 9, 13, low, false, span - 190, 2);
        y += 30;
        for (int i = 0; i < Routines.Length; i++)
        {
            int n = i;
            Button(d, left + i % 5 * (w + 8), y + (i / 5) * rh, w, rh - 7,
                Routines[i], () => PickRoutine(n), danceEnabled && i == routine);
        }
        y += 2 * rh + 4;
        float tw = (span - 24) / 4;
        Button(d, left, y, tw, 37, danceEnabled ? "Остановить танец" : "Начать танец",
            () => EnableDance(!danceEnabled), !danceEnabled);
        Button(d, left + tw + 8, y, tw, 37, dancePaused ? "Продолжить" : "Пауза",
            () =>
            {
                if (!danceEnabled) { Toast("Сначала выберите танец"); return; }
                dancePaused = !dancePaused;
                lastDanceTime = Now;
                dirty = true;
            }, dancePaused);
        Button(d, left + (tw + 8) * 2, y, tw, 37, "Следующий  ·  F9", NextMove);
        float tx = left + (tw + 8) * 3;
        d.Box(tx, y, tw, 37, 7, tile, line);
        Button(d, tx + 5, y + 4, 29, 29, "−", () => { danceRate = Math.Max(.5f, danceRate - .25f); dirty = true; });
        Button(d, end - 34, y + 4, 29, 29, "+", () => { danceRate = Math.Min(2f, danceRate + .25f); dirty = true; });
        d.T("Темп   " + danceRate.ToString("0.##") + "×", tx + 37, y + 18, 13, mint, true, tw - 74, 1);
        y += 47;
        float half = (span - 16) / 3;
        void Mode(int i, PlayOrder order, string title)
        {
            Button(d, left + i * (half + 8), y, half, 35, title, () =>
            {
                danceOrder = order;
                if (!danceEnabled) EnableDance(true);
                dirty = true;
            }, danceOrder == order);
        }
        Mode(0, PlayOrder.Cycle, "По порядку");
        Mode(1, PlayOrder.Shuffle, "Случайно");
        Mode(2, PlayOrder.Repeat, "Повтор");
        y += 61 + gap * .39f;
        d.Label("ЭФФЕКТЫ", left, y);
        d.T("Для танцев можно оставить свет и плеер выключенными", left + 130, y, 13, low, false, span - 130, 2);
        y += 20;
        float h = Math.Clamp((H - y - 104) / 2, 48, 79);
        void Extra(int n, string title, string hint, Opt flag)
        {
            Tile(d, left + n % 3 * (half + 8), y + n / 3 * h, half, h - 6, title, hint, On(flag), () =>
            {
                Flip(flag);
                if (On(flag) && !danceEnabled) EnableDance(true);
            });
        }
        Extra(0, "Конфетти", "Цветной дождь вокруг Granny", Opt.Confetti);
        Extra(1, "Неоновое кольцо", "Вращается у ног", Opt.Ring);
        Extra(2, "Прожектор", "Подсветка сверху", Opt.Spot);
        Extra(3, "Большая голова", "Увеличить голову в танце", Opt.BigHead);
        Extra(4, "Батут", "Прыжки в такт", Opt.Bounce);
        Button(d, left + 2 * (half + 8), y + h, half, h - 6, "Подбросить предметы", () => Pulse(true));
        Strip(d, "F9 — следующий танец. F8 — сброс всех эффектов и текстур.");
    }
}
