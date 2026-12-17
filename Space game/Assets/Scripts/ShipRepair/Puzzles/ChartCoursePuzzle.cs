using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Click the numbered waypoints in order to plot the ship's course.
public class ChartCoursePuzzle : ShipPuzzle
{
    private const int Count = 5;
    private const float FlashTime = 0.3f;

    private static readonly Color IdleColour = new Color(1f, 1f, 1f, 0.12f);

    private readonly Image[] waypoints = new Image[Count];
    private readonly Vector2[] positions = new Vector2[Count];
    private int next;
    private Image flashing;
    private float flashTimer;

    public override string Title => "CHART COURSE";
    public override string Instructions => "Click the waypoints in order, from 1 to 5.";

    protected override void Build()
    {
        for (int i = 0; i < Count; i++)
        {
            float x = Mathf.Lerp(-HalfSize.x + 80f, HalfSize.x - 80f, i / (Count - 1f));
            float y = Random.Range(-HalfSize.y + 70f, HalfSize.y - 70f);
            positions[i] = new Vector2(x, y);
        }

        // Faint guide lines hint at the route.
        for (int i = 1; i < Count; i++)
        {
            Image guide = UIFactory.CreateImage("Guide", Area, new Color(1f, 1f, 1f, 0.06f));
            SetLine(guide.rectTransform, positions[i - 1], positions[i], 3f);
        }

        for (int i = 0; i < Count; i++)
        {
            int index = i;
            waypoints[i] = AddImage("Waypoint " + (i + 1), Area, IdleColour, positions[i], new Vector2(58f, 58f), circle: true, clickable: true);
            AddText("Number", waypoints[i].transform, (i + 1).ToString(), 26f, UIFactory.TextColor, Vector2.zero, new Vector2(58f, 58f));
            UIPointer.On(waypoints[i]).Down = e => Click(index);
        }

        SetStatus("Next waypoint: 1");
    }

    private void Update()
    {
        if (flashing == null)
            return;

        flashTimer -= Time.unscaledDeltaTime;
        if (flashTimer <= 0f)
        {
            flashing.color = IdleColour;
            flashing = null;
        }
    }

    private void Click(int index)
    {
        if (IsSolved || index < next)
            return;

        if (index != next)
        {
            AudioManager.Play(Sfx.Error, 0.6f);
            flashing = waypoints[index];
            flashing.color = UIFactory.WithAlpha(UIFactory.DangerColor, 0.7f);
            flashTimer = FlashTime;
            return;
        }

        waypoints[index].color = UIFactory.AccentColor;
        waypoints[index].GetComponentInChildren<TMP_Text>().color = UIFactory.DarkTextColor;
        if (index > 0)
        {
            Image line = UIFactory.CreateImage("Route", Area, UIFactory.AccentColor);
            line.transform.SetSiblingIndex(0);
            SetLine(line.rectTransform, positions[index - 1], positions[index], 5f);
        }

        AudioManager.Play(Sfx.PuzzleTone, 0.8f, 0f, 1f + index * 0.12f);
        next++;

        if (next == Count)
        {
            SetStatus("Course plotted");
            Solve();
        }
        else
        {
            SetStatus("Next waypoint: " + (next + 1));
        }
    }
}
