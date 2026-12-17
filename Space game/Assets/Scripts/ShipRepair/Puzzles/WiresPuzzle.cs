using UnityEngine;
using UnityEngine.UI;

// Drag each coloured wire on the left to the plug of the same colour on the right.
public class WiresPuzzle : ShipPuzzle
{
    private const float PlugX = 270f;
    private const float WireThickness = 14f;

    private static readonly Color[] Colours =
    {
        new Color(1f, 0.3f, 0.28f),
        new Color(0.3f, 0.6f, 1f),
        new Color(1f, 0.85f, 0.25f),
        new Color(0.95f, 0.4f, 0.9f)
    };

    private static readonly float[] Rows = { 135f, 45f, -45f, -135f };

    private readonly RectTransform[] targets = new RectTransform[4];
    private RectTransform wireLayer;
    private int connected;

    public override string Title => "FIX WIRING";
    public override string Instructions => "Drag each wire on the left to the plug of the same colour on the right.";

    protected override void Build()
    {
        AddImage("Left Panel", Area, new Color(1f, 1f, 1f, 0.04f), new Vector2(-PlugX - 20f, 0f), new Vector2(110f, 360f));
        AddImage("Right Panel", Area, new Color(1f, 1f, 1f, 0.04f), new Vector2(PlugX + 20f, 0f), new Vector2(110f, 360f));
        wireLayer = UIFactory.Stretch(UIFactory.CreateRect("Wires", Area));

        int[] leftOrder = { 0, 1, 2, 3 };
        int[] rightOrder = { 0, 1, 2, 3 };
        Shuffle(leftOrder);
        Shuffle(rightOrder);

        for (int row = 0; row < Rows.Length; row++)
        {
            int right = rightOrder[row];
            AddImage("Socket", Area, Colours[right] * 0.5f, new Vector2(PlugX + 40f, Rows[row]), new Vector2(60f, WireThickness));
            targets[right] = AddImage("Plug", Area, Colours[right], new Vector2(PlugX, Rows[row]), new Vector2(40f, 34f)).rectTransform;

            int left = leftOrder[row];
            AddImage("Stub", Area, Colours[left], new Vector2(-PlugX - 40f, Rows[row]), new Vector2(60f, WireThickness));
            CreateWireEnd(left, new Vector2(-PlugX, Rows[row]));
        }

        SetStatus("Connected 0 / 4");
    }

    private void CreateWireEnd(int colour, Vector2 start)
    {
        Image wire = UIFactory.CreateImage("Wire", wireLayer, Colours[colour]);
        RectTransform wireRect = wire.rectTransform;
        wire.enabled = false;

        Image handle = AddImage("Wire End", Area, Colours[colour], start, new Vector2(40f, 34f), clickable: true);
        UIPointer pointer = UIPointer.On(handle);

        pointer.BeginDrag = e => wire.enabled = true;
        pointer.Drag = e => SetLine(wireRect, start, ToLocal(e.position), WireThickness);
        pointer.EndDrag = e =>
        {
            if (!IsOver(targets[colour], e.position))
            {
                wire.enabled = false;
                return;
            }

            SetLine(wireRect, start, targets[colour].anchoredPosition, WireThickness);
            Destroy(pointer);
            connected++;
            AudioManager.Play(Sfx.PuzzleTone, 0.8f, 0f, 1f + connected * 0.12f);
            SetStatus("Connected " + connected + " / 4");

            if (connected == Colours.Length)
                Solve();
        };
    }
}
