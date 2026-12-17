using UnityEngine;
using UnityEngine.UI;

// Drag the pieces of debris out of the filter and into the vent.
public class FilterPuzzle : ShipPuzzle
{
    private const int DebrisCount = 7;

    private static readonly Color[] DebrisColours =
    {
        new Color(0.55f, 0.42f, 0.25f),
        new Color(0.42f, 0.55f, 0.25f),
        new Color(0.6f, 0.5f, 0.35f)
    };

    private RectTransform vent;
    private int removed;

    public override string Title => "CLEAN O2 FILTER";
    public override string Instructions => "Drag all the debris into the vent on the left.";

    protected override void Build()
    {
        float ventX = -HalfSize.x + 70f;
        vent = AddImage("Vent", Area, new Color(0f, 0f, 0f, 0.55f), new Vector2(ventX, 0f), new Vector2(90f, 300f)).rectTransform;
        for (int i = 0; i < 9; i++)
            AddImage("Slat", vent, new Color(1f, 1f, 1f, 0.08f), new Vector2(0f, (i - 4) * 32f), new Vector2(76f, 6f));
        AddImage("Vent Edge", Area, UIFactory.WithAlpha(UIFactory.AccentColor, 0.5f), new Vector2(ventX + 48f, 0f), new Vector2(3f, 300f));

        // The filter mesh behind the debris.
        for (int i = 0; i < 7; i++)
            AddImage("Mesh", Area, new Color(1f, 1f, 1f, 0.04f), new Vector2(-40f + i * 55f, 0f), new Vector2(2f, HalfSize.y * 2f - 40f));

        for (int i = 0; i < DebrisCount; i++)
        {
            Vector2 position = new Vector2(Random.Range(-60f, HalfSize.x - 50f), Random.Range(-HalfSize.y + 45f, HalfSize.y - 45f));
            Vector2 size = new Vector2(Random.Range(40f, 60f), Random.Range(20f, 30f));
            Image debris = AddImage("Debris", Area, DebrisColours[i % DebrisColours.Length], position, size, circle: i % 2 == 0, clickable: true);
            debris.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 180f));
            MakeDraggable(debris);
        }

        SetStatus("Debris left: " + DebrisCount);
    }

    private void MakeDraggable(Image debris)
    {
        RectTransform rect = debris.rectTransform;
        UIPointer pointer = UIPointer.On(debris);

        pointer.BeginDrag = e => rect.SetAsLastSibling();
        pointer.Drag = e => rect.anchoredPosition = ToLocal(e.position);
        pointer.EndDrag = e =>
        {
            if (!IsOver(vent, e.position))
                return;

            Destroy(debris.gameObject);
            removed++;
            AudioManager.Play(Sfx.PuzzleTone, 0.7f, 0f, 0.6f + removed * 0.05f);

            int left = DebrisCount - removed;
            SetStatus(left > 0 ? "Debris left: " + left : "Filter clean");
            if (left == 0)
                Solve();
        };
    }
}
