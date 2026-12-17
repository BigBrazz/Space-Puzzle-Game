using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum PuzzleType
{
    FixWiring,
    ClearAsteroids,
    ChartCourse,
    StartReactor,
    CleanFilter,
    CalibrateThrusters
}

// Base for the small repair mini-games. Each puzzle builds its own UI inside the play area GameUI gives it.
// Positions are relative to the centre of the play area. Puzzles run on unscaled time because the
// game is frozen while one is open.
public abstract class ShipPuzzle : MonoBehaviour
{
    public event Action Solved;
    public event Action<string> StatusChanged;

    public abstract string Title { get; }
    public abstract string Instructions { get; }

    protected RectTransform Area { get; private set; }
    protected bool IsSolved { get; private set; }
    protected Vector2 HalfSize => Area.rect.size * 0.5f;

    public static ShipPuzzle Create(PuzzleType type, GameObject host)
    {
        switch (type)
        {
            case PuzzleType.FixWiring: return host.AddComponent<WiresPuzzle>();
            case PuzzleType.ClearAsteroids: return host.AddComponent<AsteroidsPuzzle>();
            case PuzzleType.ChartCourse: return host.AddComponent<ChartCoursePuzzle>();
            case PuzzleType.StartReactor: return host.AddComponent<ReactorPuzzle>();
            case PuzzleType.CleanFilter: return host.AddComponent<FilterPuzzle>();
            default: return host.AddComponent<CalibratePuzzle>();
        }
    }

    public void Begin(RectTransform area)
    {
        Area = area;
        Build();
    }

    protected abstract void Build();

    protected void Solve()
    {
        if (IsSolved)
            return;

        IsSolved = true;
        Solved?.Invoke();
    }

    protected void SetStatus(string text)
    {
        StatusChanged?.Invoke(text);
    }

    // ---------------------------------------------------------------- Helpers for building puzzle pieces

    protected Vector2 ToLocal(Vector2 screenPosition)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(Area, screenPosition, null, out Vector2 local);
        return local;
    }

    protected static bool IsOver(RectTransform target, Vector2 screenPosition)
    {
        return RectTransformUtility.RectangleContainsScreenPoint(target, screenPosition, null);
    }

    protected Image AddImage(string name, Transform parent, Color colour, Vector2 position, Vector2 size,
        bool circle = false, bool clickable = false)
    {
        Image image = UIFactory.CreateImage(name, parent, colour);
        if (circle)
            image.sprite = UIFactory.GetCircleSprite();
        image.raycastTarget = clickable;

        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return image;
    }

    protected TextMeshProUGUI AddText(string name, Transform parent, string text, float size, Color colour, Vector2 position, Vector2 box)
    {
        TextMeshProUGUI label = UIFactory.CreateText(name, parent, text, size, colour, TextAlignmentOptions.Center, FontStyles.Bold);
        RectTransform rect = label.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = box;
        return label;
    }

    // Stretches a thin image between two points to draw a line.
    protected static void SetLine(RectTransform line, Vector2 from, Vector2 to, float thickness)
    {
        Vector2 delta = to - from;
        line.anchorMin = line.anchorMax = new Vector2(0.5f, 0.5f);
        line.pivot = new Vector2(0f, 0.5f);
        line.anchoredPosition = from;
        line.sizeDelta = new Vector2(delta.magnitude, thickness);
        line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
    }

    protected static void Shuffle<T>(T[] items)
    {
        for (int i = items.Length - 1; i > 0; i--)
        {
            int j = UnityEngine.Random.Range(0, i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
