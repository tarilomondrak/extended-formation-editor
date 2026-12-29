using System;
using ExtendedFormationEditor.Core;
using ExtendedFormationEditor.Core.Plot;
using Noesis;

namespace ExtendedFormationEditor.UI.Plot;

/// <summary>North-up range rings, bearing spokes and outer range labels.</summary>
internal sealed class PlotGrid
{
    private const float LabelWidth = 62;
    private const float LabelHeight = 20;
    private const float LabelGap = 3;
    private const float PrincipalSpokeExtensionPixels = 6;
    private const string DashPattern = "4 4";

    private readonly Ellipse[] rings = new Ellipse[PlotGridLayout.MaximumRings];
    private readonly Line[] diameters = new Line[PlotGridLayout.MaximumDiameters];
    private PlotGridLayout layout;
    private float headingDegrees;
    private float centreX;
    private float centreY;
    private float radiusPixels;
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

    internal void SetLayout(PlotScale scale, StationSnapping snapping,
        BearingReference reference, float headingDegrees)
    {
        layout = new PlotGridLayout(scale, snapping, reference);
        this.headingDegrees = headingDegrees;
        StyleGuides(rings, layout.RingCount, layout.IsRingDashed);
        StyleGuides(diameters, layout.DiameterCount, layout.IsSpokeDashed);

        string range = Polar.FormatRange(scale.RadiusNm) + " NM";
        north.Text = range;
        east.Text = range;
        south.Text = range;
        west.Text = range;
    }

    private static void StyleGuides(Shape[] shapes, int count, Func<int, bool> isDashed)
    {
        for (int index = 0; index < shapes.Length; index++)
        {
            Shape shape = shapes[index];
            shape.Visibility = index < count ? Visibility.Visible : Visibility.Collapsed;
            if (index < count)
            {
                shape.StrokeDashArray = isDashed(index) ? DashPattern : string.Empty;
            }
        }
    }

    /// <summary>Returns a nonpositive radius if the grid cannot fit.</summary>
    internal float Resize(float centreX, float centreY)
    {
        // Reserve label space on both axes before fitting a circle into the remaining area.
        this.centreX = centreX;
        this.centreY = centreY;
        float labelOffset = Math.Min(centreX - LabelWidth,
            centreY - LabelHeight - EditorStyle.PanelInset);
        radiusPixels = labelOffset - LabelGap - PrincipalSpokeExtensionPixels;
        if (radiusPixels <= 0)
        {
            return radiusPixels;
        }

        ResizeRings();
        PositionSpokes();
        PositionLabels(labelOffset);

        return radiusPixels;
    }

    private void ResizeRings()
    {
        for (int index = 0; index < layout.RingCount; index++)
        {
            float ringRadiusPixels = radiusPixels * (float)layout.RingRadiusFraction(index);
            Ellipse ring = rings[index];
            ring.Width = 2 * ringRadiusPixels;
            ring.Height = 2 * ringRadiusPixels;
            Canvas.SetLeft(ring, centreX - ringRadiusPixels);
            Canvas.SetTop(ring, centreY - ringRadiusPixels);
        }
    }

    internal void FollowHeading(float headingDegrees)
    {
        this.headingDegrees = headingDegrees;
        if (radiusPixels > 0 && layout.Reference == BearingReference.RelativeToBow)
        {
            PositionSpokes();
        }
    }

    private void PositionSpokes()
    {
        for (int index = 0; index < layout.DiameterCount; index++)
        {
            float lengthPixels = radiusPixels;
            if (layout.IsPrincipalSpoke(index))
            {
                lengthPixels += PrincipalSpokeExtensionPixels;
            }

            var (rightPixels, downPixels) = PlotProjection.BearingOffset(
                layout.SpokeBearingDegrees(index, headingDegrees), lengthPixels);

            Line diameter = diameters[index];
            diameter.X1 = centreX + (float)rightPixels;
            diameter.Y1 = centreY + (float)downPixels;
            diameter.X2 = centreX - (float)rightPixels;
            diameter.Y2 = centreY - (float)downPixels;
        }
    }

    internal void UpdateLabelVisibility(HighlightLayout? readout)
    {
        UpdateLabelVisibility(north, readout);
        UpdateLabelVisibility(east, readout);
        UpdateLabelVisibility(south, readout);
        UpdateLabelVisibility(west, readout);
    }

    private void UpdateLabelVisibility(TextBlock label, HighlightLayout? readout)
    {
        // The labels belong to the canvas; the selection uses the leader as its origin.
        bool overlap = readout.HasValue && readout.Value.Overlaps(
            Canvas.GetLeft(label) - centreX, Canvas.GetTop(label) - centreY,
            LabelWidth, LabelHeight);
        label.Visibility = overlap ? Visibility.Collapsed : Visibility.Visible;
    }

    private void PositionLabels(float offset)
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
