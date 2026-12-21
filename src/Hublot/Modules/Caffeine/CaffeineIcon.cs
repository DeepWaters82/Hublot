using Hublot.Interop;
using Hublot.Shell;

namespace Hublot.Modules.Caffeine;

/// <summary>
/// Mug de café (grille de 16, toute la hauteur), pour la zone de notification et les cartes : contour à la couleur
/// du texte de la barre des tâches, café à la couleur d’accentuation de Windows (orange pour une extinction
/// programmée), trois niveaux (pleine, moitié, vide) et, à l’activation, la tasse qui se remplit puis deux volutes de
/// fumée qui montent (animation pilotée par <see cref="CaffeineTray"/>).
/// </summary>
internal static class CaffeineIcon
{
    /// <summary>Orange d’extinction, plus soutenu sur une barre des tâches claire.</summary>
    public static uint ShutdownColor(bool light) => light ? 0xFFD83B01 : 0xFFFF9A3C;

    /// <summary>Violet de mise en veille programmée (3.9.5), plus soutenu sur une barre des tâches claire.</summary>
    public static uint SleepColor(bool light) => light ? 0xFF6B4FBB : 0xFFB9A4FF;

    /// <summary>Bleu nuit de veille prolongée programmée (3.9.6), plus soutenu sur une barre des tâches claire.</summary>
    public static uint HibernateColor(bool light) => light ? 0xFF2B5797 : 0xFF7FB2FF;

    /// <summary>Contour et café pour la zone de notification (barre des tâches claire ou sombre).</summary>
    public static (uint Ink, uint Accent) TrayColors()
    {
        bool light = Theme.SystemUsesLightTheme();
        return (light ? 0xFF1C1C1C : 0xFFFFFFFF, TrayIconRenderer.TrayColors(light).Top);
    }

    /// <summary>Icône de la zone de notification (handle à détruire par l’appelant).</summary>
    public static nint Render(int size, float level, uint fill, uint ink, float steam)
    {
        using var c = new Canvas(size, size);
        c.Clear();
        Draw(c, new RectF(0, 0, size, size), level, fill, ink, steam, tray: true);
        c.Flush();
        return c.ToIcon();
    }

    /// <summary>
    /// Tasse dans <paramref name="box"/> (carré). <paramref name="level"/> : 0 à 1, négatif = Caféine désactivé
    /// (contour estompé, tasse vide). <paramref name="steam"/> : avancée de la fumée (0 à 1), négatif = pas de fumée.
    /// </summary>
    /// <remarks>
    /// 3.9.2 : forme de mug (bord fermé, parois droites, fond arrondi, anse ronde), sans soucoupe, qui occupe toute
    /// la hauteur ; trait d'un nombre entier de pixels et parois / bord calés sur la grille : net à 16, 20 et 24 px.
    /// </remarks>
    public static void Draw(Canvas c, RectF box, float level, uint fill, uint ink, float steam, bool tray = false)
    {
        // Zone de notification (3.9.6) : trait plus épais (2 px à 16-20, 3 px à 24, 4 px à 32) pour mieux ressortir
        // parmi les icônes de Windows ; carte : trait fin (1 / 11 de la taille).
        float stroke = tray ? Math.Max(2, MathF.Round(box.Width / 8f)) : Math.Max(1, MathF.Round(box.Width / 11f));
        if (steam < 0)
        {
            DrawCup(c, box, level, fill, ink, stroke, tray);
            return;
        }

        // Fumée (3.9.5, plus marquée et plus longue) : la tasse s'abaisse doucement (jusqu'à 78 %, ancrée en bas) pour
        // libérer le haut du carré (le fond ne bouge pas), deux volutes montent du bord en ondulant et en s'élargissant — deux bouffées, celle
        // de droite un peu après celle de gauche, trait aussi épais que la tasse —, puis la tasse reprend sa taille.
        float u = box.Width / 16f;
        float phase = Math.Clamp(steam, 0, 1);
        float dip = Math.Min(SmoothStep(phase / 0.15f), SmoothStep((1 - phase) / 0.25f));
        float scale = 1 - 0.22f * dip, size = box.Width * scale;
        var cupBox = new RectF(box.X + (box.Width - size) / 2, box.Bottom - size - 2.0f * u * (1 - scale), size, size);
        var (rim, left, right) = DrawCup(c, cupBox, level, fill, ink, stroke, tray);

        const int puffs = 2;
        float top = box.Y + stroke / 2, baseY = rim - stroke;
        float span = baseY - top, len = 0.85f * span;
        if (span < 1) return;
        float cx = (left + right) / 2;
        Span<PointF> wisp = stackalloc PointF[10];
        for (int w = 0; w < 2; w++)
        {
            float local = phase * (puffs + 0.25f) - w * 0.25f;
            if (local < 0 || local >= puffs) continue;
            float rise = local % 1;
            float alpha = MathF.Pow(MathF.Sin(MathF.PI * rise), 0.5f) * dip;
            if (alpha < 0.03f) continue;
            float x = cx + (w == 0 ? -0.22f : 0.22f) * (right - left);
            float tail = baseY + 0.3f * len - (span - 0.7f * len) * (float)Easing.Decelerate(rise);
            for (int i = 0; i < wisp.Length; i++)
            {
                float t = i / (float)(wisp.Length - 1);
                float wave = MathF.Sin((t * 1.1f + rise * 0.9f + w * 0.5f) * MathF.PI * 2) * 0.8f * u * (0.3f + 0.7f * t);
                wisp[i] = new(x + wave, Math.Clamp(tail - t * len, top, baseY));
            }
            c.StrokePolyline(wisp, stroke, Shell.PopupRenderer.WithAlpha(ink, alpha));
        }
    }

    /// <summary>La tasse seule dans <paramref name="box"/> ; renvoie le bord et les parois (pour la fumée).</summary>
    private static (float Rim, float Left, float Right) DrawCup(Canvas c, RectF box, float level, uint fill, uint ink, float stroke, bool tray)
    {
        float u = box.Width / 16f;
        // Trait impair : centre sur un demi-pixel ; pair : sur un pixel entier (bords nets).
        float Snap(float v) => (int)stroke % 2 == 1 ? MathF.Floor(v) + 0.5f : MathF.Round(v);
        // Désactivé : contour estompé (moins dans la zone de notification, où il doit rester lisible).
        uint line = level < 0 ? Shell.PopupRenderer.WithAlpha(ink, tray ? 0.8f : 0.6f) : ink;

        // Centrage optique (3.9.3) : le CORPS de la tasse est centré dans le carré, l'anse dépasse à droite dans la marge
        // (centrer le cadre anse comprise décalait visiblement la tasse vers la gauche). Paroi gauche et bord calés sur
        // la grille, paroi droite en miroir ; marge du haut reportée en bas. La fumée monte dans la marge du haut.
        // Trait épais : corps un peu plus étroit, pour que l'anse garde son trou.
        float left = Snap(box.X + (tray ? 3.75f : 3.3f) * u), right = 2 * (box.X + box.Width / 2) - left, rim = Snap(box.Y + 2.0f * u + stroke / 2);
        float marginY = rim - stroke / 2 - box.Y;
        float floor = box.Bottom - marginY - stroke / 2, height = floor - rim;
        float bend = rim + 0.5f * height, cx = (left + right) / 2, rx = (right - left) / 2;
        float ry = floor - bend;

        // Café : intérieur de la tasse (retrait du trait et d'un petit jour), du fond jusqu'au niveau.
        if (level > 0.01f)
        {
            float inset = stroke / 2 + Math.Max(1, MathF.Round(0.8f * u));
            float li = left + inset, ri = right - inset, rxi = rx - inset, ryi = ry - inset;
            float top = rim + inset, bottom = bend + ryi;
            float surface = bottom - Math.Clamp(level, 0, 1) * (bottom - top);
            Span<PointF> coffee = stackalloc PointF[24];
            int n = 0;
            const int arc = 18;
            if (surface <= bend)
            {
                coffee[n++] = new(li, surface);
                for (int i = 0; i <= arc; i++)
                {
                    double a = Math.PI - Math.PI * i / arc;
                    coffee[n++] = new(cx + rxi * (float)Math.Cos(a), bend + ryi * (float)Math.Sin(a));
                }
                coffee[n++] = new(ri, surface);
            }
            else
            {
                // Plus bas que le début de l'arrondi : seulement la calotte sous la surface.
                double k = Math.Asin(Math.Clamp((surface - bend) / ryi, 0, 1));
                for (int i = 0; i <= arc; i++)
                {
                    double a = Math.PI - k - (Math.PI - 2 * k) * i / arc;
                    coffee[n++] = new(cx + rxi * (float)Math.Cos(a), bend + ryi * (float)Math.Sin(a));
                }
            }
            if (n >= 3) c.FillPolygon(coffee[..n], fill, 0);
        }

        // Contour : bord, paroi gauche, fond arrondi, paroi droite, retour au bord (tracé fermé, jointures rondes).
        Span<PointF> cup = stackalloc PointF[26];
        int m = 0;
        cup[m++] = new(right, rim);
        cup[m++] = new(left, rim);
        const int bottomSteps = 20;
        for (int i = 0; i <= bottomSteps; i++)
        {
            double a = Math.PI - Math.PI * i / bottomSteps;
            cup[m++] = new(cx + rx * (float)Math.Cos(a), bend + ry * (float)Math.Sin(a));
        }
        cup[m++] = new(right, rim);
        cup[m++] = new(left, rim);
        c.StrokePolyline(cup[..m], stroke, line);

        // Anse : demi-ellipse accrochée à la paroi droite.
        Span<PointF> handle = stackalloc PointF[13];
        float hrx = Math.Min(2.8f * u, box.Right - stroke / 2 - right - 0.25f * u), hcy = rim + 0.27f * height, hry = 0.21f * height;
        for (int i = 0; i < handle.Length; i++)
        {
            double a = -Math.PI / 2 + Math.PI * i / (handle.Length - 1);
            handle[i] = new(right + hrx * (float)Math.Cos(a), hcy + hry * (float)Math.Sin(a));
        }
        c.StrokePolyline(handle, stroke, line);
        return (rim, left, right);
    }

    private static float SmoothStep(float x)
    {
        x = Math.Clamp(x, 0, 1);
        return x * x * (3 - 2 * x);
    }
}
