using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Watch the lights flash in a pattern, then repeat it. The pattern grows by one each round.
public class ReactorPuzzle : ShipPuzzle
{
    private const int Rounds = 4;
    private const float CellSize = 92f;
    private const float CellGap = 104f;

    private static readonly Color CellColour = new Color(1f, 1f, 1f, 0.08f);
    private static readonly float[] Semitones = { 0, 2, 4, 7, 9, 12, 14, 16, 19 };

    private readonly Image[] cells = new Image[9];
    private readonly Image[] roundLights = new Image[Rounds];
    private readonly int[] pattern = new int[Rounds];
    private int round;
    private int step;
    private bool acceptingInput;

    public override string Title => "START REACTOR";
    public override string Instructions => "Watch the lights, then click them in the same order.";

    protected override void Build()
    {
        for (int i = 0; i < Rounds; i++)
        {
            pattern[i] = Random.Range(0, cells.Length);
            roundLights[i] = AddImage("Round " + (i + 1), Area, CellColour, new Vector2((i - (Rounds - 1) / 2f) * 46f, 168f), new Vector2(36f, 8f));
        }

        for (int i = 0; i < cells.Length; i++)
        {
            int index = i;
            Vector2 position = new Vector2((i % 3 - 1) * CellGap, -(i / 3 - 1) * CellGap - 20f);
            cells[i] = AddImage("Cell " + i, Area, CellColour, position, new Vector2(CellSize, CellSize), clickable: true);
            UIPointer.On(cells[i]).Down = e => Click(index);
        }

        StartCoroutine(PlayPattern(0.6f));
    }

    private IEnumerator PlayPattern(float delay)
    {
        acceptingInput = false;
        SetStatus("Watch...");
        yield return new WaitForSecondsRealtime(delay);

        for (int i = 0; i <= round; i++)
        {
            yield return Light(pattern[i], 0.45f);
            yield return new WaitForSecondsRealtime(0.15f);
        }

        step = 0;
        acceptingInput = true;
        SetStatus("Your turn");
    }

    private IEnumerator Light(int index, float time)
    {
        AudioManager.Play(Sfx.PuzzleTone, 0.8f, 0f, Mathf.Pow(2f, Semitones[index] / 12f));
        cells[index].color = UIFactory.AccentColor;
        yield return new WaitForSecondsRealtime(time);
        cells[index].color = CellColour;
    }

    private void Click(int index)
    {
        if (!acceptingInput || IsSolved)
            return;

        if (index != pattern[step])
        {
            AudioManager.Play(Sfx.Error, 0.6f);
            StartCoroutine(FailRound(index));
            return;
        }

        StartCoroutine(Light(index, 0.2f));
        step++;
        if (step <= round)
            return;

        acceptingInput = false;
        roundLights[round].color = UIFactory.AccentColor;
        round++;

        if (round == Rounds)
        {
            SetStatus("Reactor online");
            Solve();
        }
        else
        {
            StartCoroutine(PlayPattern(0.7f));
        }
    }

    private IEnumerator FailRound(int index)
    {
        acceptingInput = false;
        SetStatus("Wrong light - watch again");
        cells[index].color = UIFactory.WithAlpha(UIFactory.DangerColor, 0.7f);
        yield return new WaitForSecondsRealtime(0.4f);
        cells[index].color = CellColour;
        StartCoroutine(PlayPattern(0.5f));
    }
}
