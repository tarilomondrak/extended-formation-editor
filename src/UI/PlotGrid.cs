using System;
using ExtendedFormationEditor.Core;
using Noesis;

namespace ExtendedFormationEditor.UI;

/// <summary>North-up range rings, bearing spokes and outer range labels.</summary>
internal sealed class PlotGrid
{
    private const int SpokeStepDegrees = 30;
    private const float LabelWidth = 62;
    private const float LabelHeight = 20;
    private const float LabelGap = 3;

    private readonly Ellipse[] rings = new Ellipse[PlotScale.RingCount];
    private readonly Line[] diameters = new Line[180 / SpokeStepDegrees];
    private readonly TextBlock north = CreateLabel();
    private readonly TextBlock east = CreateLabel();
    private readonly TextBlock south = CreateLabel();
    private readonly TextBlock west = CreateLabel();

    internal PlotGrid(Canvas canvas, Brush stroke)
    {
        // Match the native FormationView bullseye without binding its live station controls.
        for (int index = 0; index < rings.Length; index++)
        {
            rings[index] = new Ellipse { Stroke = stroke, StrokeThickness = 1, Opacity = 0.25f };
            canvas.Children.Add(rings[index]);
        }

        // Each diameter supplies two opposite spokes.
        for (int index = 0; index < diameters.Length; index++)
        {
            diameters[index] = new Line { Stroke = stroke, StrokeThickness = 1, Opacity = 0.25f };
            canvas.Children.Add(diameters[index]);
        }

        canvas.Children.Add(north);
        canvas.Children.Add(east);
        canvas.Children.Add(south);
        canvas.Children.Add(west);
    }

    private static TextBlock CreateLabel() => new()
    {
        TextAlignment = TextAlignment.Center,
        Width = LabelWidth,
        Height = LabelHeight
    };

    internal void SetScale(PlotScale scale)
    {
        string range = Polar.FormatRange(scale.RadiusNm) + " NM";
        north.Text = range;
        east.Text = range;
        south.Text = range;
        west.Text = range;
    }

    /// <summary>Returns a nonpositive radius if the grid cannot fit.</summary>
    internal float Resize(float centreX, float centreY)
    {
        // Reserve label space on both axes before fitting a circle into the remaining area.
        float radiusPixels = Math.Min(centreX - LabelWidth, centreY - LabelHeight) - LabelGap;
        if (radiusPixels <= 0)
        {
            return radiusPixels;
        }

        ResizeRings(centreX, centreY, radiusPixels);
        ResizeSpokes(centreX, centreY, radiusPixels);
        PositionLabels(centreX, centreY, radiusPixels + LabelGap);

        return radiusPixels;
    }

    private void ResizeRings(float centreX, float centreY, float radiusPixels)
    {
        for (int index = 0; index < rings.Length; index++)
        {
            float ringRadiusPixels = radiusPixels * (index + 1) / rings.Length;
            Ellipse ring = rings[index];
            ring.Width = 2 * ringRadiusPixels;
            ring.Height = 2 * ringRadiusPixels;
            Canvas.SetLeft(ring, centreX - ringRadiusPixels);
            Canvas.SetTop(ring, centreY - ringRadiusPixels);
        }
    }

    private void ResizeSpokes(float centreX, float centreY, float radiusPixels)
    {
        for (int index = 0; index < diameters.Length; index++)
        {
            var (rightPixels, downPixels) = PlotProjection.BearingOffset(
                index * SpokeStepDegrees, radiusPixels);

            Line diameter = diameters[index];
            diameter.X1 = centreX + (float)rightPixels;
            diameter.Y1 = centreY + (float)downPixels;
            diameter.X2 = centreX - (float)rightPixels;
            diameter.Y2 = centreY - (float)downPixels;
        }
    }

    private void PositionLabels(float centreX, float centreY, float offset)
    {
        Canvas.SetLeft(north, centreX - LabelWidth / 2);
        Canvas.SetTop(north, centreY - offset - LabelHeight);
        Canvas.SetLeft(south, centreX - LabelWidth / 2);
        Canvas.SetTop(south, centreY + offset);
        Canvas.SetLeft(west, centreX - offset - LabelWidth);
        Canvas.SetTop(west, centreY - LabelHeight / 2);
        Canvas.SetLeft(east, centreX + offset);
        Canvas.SetTop(east, centreY - LabelHeight / 2);
    }
}
