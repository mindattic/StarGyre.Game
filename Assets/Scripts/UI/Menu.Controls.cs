using UnityEngine;

namespace StarGyre
{
    /// <summary>
    /// The pages where every control is given its keys and buttons (RSG-T339): flying on one, the menus themselves on another. Choose a place and
    /// press what is to go there. All of it can be done with whatever the player is holding: keys, a controller, or the mouse alone.
    /// </summary>
    public sealed partial class Menu
    {
        int column;
        bool Keyed => page == Page.Controls || page == Page.MenuKeys;

        static readonly string[] ActNames =
        {
            "Orbit left", "Orbit right", "Fire", "Barrel roll", "Insert coin", "Pause",
            "Menu up", "Menu down", "Menu left", "Menu right", "Menu select", "Menu back", "Previous page", "Next page"
        };

        void FillControls()
        {
            bool flying = page == Page.Controls;
            int from = flying ? 0 : Controls.Flying, to = flying ? Controls.Flying : ActNames.Length;
            for (int a = from; a < to; a++)
            {
                var act = (Controls.Act)a;
                items.Add(new Item { Label = ActNames[a], Act = a, Go = () => Controls.Listen(act, column) });
            }
            if (flying) Add("Menu controls", () => Open(Page.MenuKeys)).Gap = 12f;
            Item reset = Add("Restore default controls", Controls.Restore);
            if (!flying) reset.Gap = 12f;
            Add("Back", Back);
        }

        // The name has a quarter of the row, and the four places the rest of it.
        const float Named = 0.26f;
        static Rect Cell(Rect r, int k)
        {
            float x = r.width * Named, wide = (r.width - x) / Controls.Slots;
            return new Rect(r.x + x + wide * k + (k >= 2 ? 8f : 0f), r.y + 3f, wide - 12f, r.height - 6f);
        }

        static int ColumnAt(Rect r, float x) => Mathf.Clamp((int)((x - r.x - r.width * Named) / (r.width * (1f - Named)) * Controls.Slots), 0, Controls.Slots - 1);

        void ControlsHead(float x, float y, float wide)
        {
            var r = new Rect(x, y, wide, 32f);
            if (GameInput.I.TouchUi) Ui.Text(new Rect(x, 176f, wide, 26f), Words.Of("On the glass: hold left or right to orbit, swipe across to roll. The gun fires itself."), 14, Ui.Dim, TextAnchor.MiddleLeft, FontStyle.Normal);
            Rect a = Cell(r, 0), b = Cell(r, 2);
            Ui.Text(a, Words.Of("Keyboard and mouse"), 13, Ui.Accent, TextAnchor.MiddleLeft);
            Ui.Text(b, Words.Of("Controller"), 13, Ui.Accent, TextAnchor.MiddleLeft);
            Ui.Fill(new Rect(x, y + 33f, wide, 1f), Ui.Line);
            if (Controls.Refused != null) Ui.Text(new Rect(x, Ui.Height - 88f, wide, 26f), Words.Of(Controls.Refused, Words.Of(ActNames[(int)Controls.RefusedFor])), 15, Look.Danger, TextAnchor.MiddleLeft, FontStyle.Normal);
        }

        void ControlRow(Item it, Rect r, bool on, float t)
        {
            Color c = on ? Ui.White : Ui.Dim;
            c.a *= t;
            if (on) Ui.Fill(new Rect(r.x, r.y + 9f, 3f, r.height - 18f), new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, t));
            Ui.Text(new Rect(r.x + (on ? 16f : 0f), r.y, r.width * Named - 24f, r.height), Words.Of(it.Label), 19, c, TextAnchor.MiddleLeft, on ? FontStyle.Bold : FontStyle.Normal);
            var act = (Controls.Act)it.Act;
            for (int k = 0; k < Controls.Slots; k++)
            {
                Rect cell = Cell(r, k);
                bool here = on && k == column, asked = Controls.Listening && Controls.Asked == act && Controls.AskedSlot == k;
                Ui.Fill(cell, new Color(1f, 1f, 1f, (here ? 0.14f : 0.045f) * t));
                if (here || asked) Ui.Fill(new Rect(cell.x, cell.yMax - 2f, asked ? cell.width * Mathf.Clamp01(Controls.Left / 6f) : cell.width, 2f), Ui.Accent);
                string name = asked ? Words.Of(k < 2 ? "Press a key" : "Press a button") : Controls.NameOf(act, k);
                Color ink = asked || here ? Ui.Accent : Ui.Dim;
                ink.a *= t;
                Ui.Text(new Rect(cell.x + 10f, cell.y, cell.width - 14f, cell.height), name == "" ? "-" : name, 16, ink, TextAnchor.MiddleLeft, FontStyle.Normal);
            }
        }
    }
}
