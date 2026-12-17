using UnityEngine;
using UnityEngine.UI;

// A needle sweeps along each gauge. Stop it inside the green zone to calibrate that thruster.
public class CalibratePuzzle : ShipPuzzle
{
    private const int Gauges = 3;
    private const float TrackWidth = 440f;
    private const float TrackX = -70f;
    private const float ZoneWidth = 80f;
    private const float FlashTime = 0.3f;

    private static readonly float[] Speeds = { 280f, 340f, 400f };
    private static readonly Color ZoneColour = new Color(0.3f, 0.9f, 0.45f, 0.45f);

    private readonly RectTransform[] needles = new RectTransform[Gauges];
    private readonly Image[] zones = new Image[Gauges];
    private readonly Image[] tracks = new Image[Gauges];
    private int active;
    private float needleX;
    private float direction = 1f;
    private float flashTimer;

    public override string Title => "CALIBRATE THRUSTERS";
    public override string Instructions => "Press STOP (or Space) when the needle is inside the green zone.";

    protected override void Build()
    {
        for (int i = 0; i < Gauges; i++)
        {
            float y = 120f - i * 120f;
            AddText("Label", Area, "THRUSTER " + (i + 1), 16f, UIFactory.MutedColor, new Vector2(TrackX - TrackWidth / 2f + 60f, y + 34f), new Vector2(120f, 24f));
            tracks[i] = AddImage("Track", Area, new Color(1f, 1f, 1f, 0.08f), new Vector2(TrackX, y), new Vector2(TrackWidth, 30f));

            float zoneX = Random.Range(-TrackWidth / 2f + ZoneWidth, TrackWidth / 2f - ZoneWidth);
            zones[i] = AddImage("Zone", tracks[i].transform, ZoneColour, new Vector2(zoneX, 0f), new Vector2(ZoneWidth, 30f));
            needles[i] = AddImage("Needle", tracks[i].transform, Color.white, new Vector2(-TrackWidth / 2f, 0f), new Vector2(6f, 46f)).rectTransform;
        }

        Button stop = UIFactory.CreateButton(Area, "Stop", Stop, primary: true);
        RectTransform stopRect = (RectTransform)stop.transform;
        stopRect.anchorMin = stopRect.anchorMax = stopRect.pivot = new Vector2(0.5f, 0.5f);
        stopRect.anchoredPosition = new Vector2(TrackX + TrackWidth / 2f + 95f, 0f);
        stopRect.sizeDelta = new Vector2(130f, 90f);

        needleX = -TrackWidth / 2f;
        SetStatus("Calibrated 0 / " + Gauges);
    }

    private void Update()
    {
        if (IsSolved)
            return;

        if (Input.GetKeyDown(KeyCode.Space))
            Stop();

        float half = TrackWidth / 2f;
        needleX += direction * Speeds[active] * Time.unscaledDeltaTime;
        if (needleX > half || needleX < -half)
        {
            needleX = Mathf.Clamp(needleX, -half, half);
            direction = -direction;
        }
        needles[active].anchoredPosition = new Vector2(needleX, 0f);

        if (flashTimer > 0f)
        {
            flashTimer -= Time.unscaledDeltaTime;
            if (flashTimer <= 0f)
                tracks[active].color = new Color(1f, 1f, 1f, 0.08f);
        }
    }

    private void Stop()
    {
        if (IsSolved)
            return;

        float zoneX = zones[active].rectTransform.anchoredPosition.x;
        if (Mathf.Abs(needleX - zoneX) > ZoneWidth / 2f)
        {
            AudioManager.Play(Sfx.Error, 0.6f);
            tracks[active].color = UIFactory.WithAlpha(UIFactory.DangerColor, 0.35f);
            flashTimer = FlashTime;
            return;
        }

        zones[active].color = new Color(0.3f, 0.9f, 0.45f, 0.9f);
        needles[active].GetComponent<Image>().color = UIFactory.AccentColor;
        tracks[active].color = new Color(1f, 1f, 1f, 0.08f);
        AudioManager.Play(Sfx.PuzzleTone, 0.8f, 0f, 1f + active * 0.15f);

        active++;
        SetStatus("Calibrated " + active + " / " + Gauges);
        if (active == Gauges)
        {
            active = Gauges - 1;
            Solve();
            return;
        }

        needleX = -TrackWidth / 2f;
        direction = 1f;
    }
}
