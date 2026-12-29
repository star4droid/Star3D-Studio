using System; using System.Collections.Generic; using System.Linq; using Avalonia; using Avalonia.Controls; using Avalonia.Input; using Avalonia.Layout; using Avalonia.Media; using Avalonia.Threading; using UnityEditor.Overlays;
namespace Star3D.Editor;
using Rect = Avalonia.Rect; using Color = Avalonia.Media.Color;
/// The box around the small picture of a camera: hold its middle to move it, an edge or a corner to make it larger or smaller, its name to choose a camera.
sealed class CameraBox : Panel {
    readonly Main main; readonly Border frame = new() { IsHitTestVisible = false, BorderThickness = new(1.5) }, tag; readonly TextBlock name = Ui.Text("", 11.5, C.Text, wrap: false); readonly Border hold = new() { Background = Brushes.Transparent, Name = "camera box" };
    const double Reach = 18; Point from; Rect was; int side; bool held, moved; Rect at;
    public CameraBox(Main m) {
        main = m; Name = "seen"; FlowDirection = Avalonia.Media.FlowDirection.LeftToRight; name.TextTrimming = Avalonia.Media.TextTrimming.CharacterEllipsis; name.Margin = new(5, 1); frame.HorizontalAlignment = hold.HorizontalAlignment = HorizontalAlignment.Left; frame.VerticalAlignment = hold.VerticalAlignment = VerticalAlignment.Top;
        tag = new Border { Name = "camera name", IsHitTestVisible = false, Background = C.Hex("#C014171C"), CornerRadius = new(0, 0, 6, 0), MinHeight = 24, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { name, new Icon("chevron-down", 14) { Margin = new(0, 0, 4, 0) } } } };
        Children.Add(hold); Children.Add(frame); Children.Add(tag); m.View.SeenChanged += Fit; Fit();
        hold.PointerPressed += (_, e) => { if (held) { e.Handled = true; return; } var p = e.GetPosition(this); (from, was, held, moved) = (p, at, true, false); side = Side(p); e.Pointer.Capture(hold); e.PreventGestureRecognition(); e.Handled = true; frame.BorderBrush = C.Accent; };
        hold.PointerMoved += (_, e) => { var p = e.GetPosition(this); if (!held) { hold.Cursor = new(Side(p) switch { 1 or 2 or 3 => Avalonia.Input.StandardCursorType.SizeWestEast, 4 or 8 or 12 => Avalonia.Input.StandardCursorType.SizeNorthSouth, 5 => Avalonia.Input.StandardCursorType.TopLeftCorner, 6 => Avalonia.Input.StandardCursorType.TopRightCorner, 9 => Avalonia.Input.StandardCursorType.BottomLeftCorner, 10 => Avalonia.Input.StandardCursorType.BottomRightCorner, _ => Avalonia.Input.StandardCursorType.SizeAll }); return; }
            e.PreventGestureRecognition(); e.Handled = true; var d = p - from; if (!moved && Math.Abs(d.X) + Math.Abs(d.Y) < 7) return; moved = true; main.View.PlaceSeen(side == 0 ? new Rect(was.X + d.X, was.Y + d.Y, was.Width, was.Height) : Pulled(d), side); };
        hold.PointerReleased += (_, e) => { if (!held) return; bool tap = !moved; held = false; e.Pointer.Capture(null); e.Handled = true; Fit(); if (!tap) { main.View.KeepSeen(); return; } if (from.X < at.X + Math.Max(tag.Bounds.Width, 60) + 6 && from.Y < at.Y + 46) main.View.PickCamera(tag); };
        hold.PointerCaptureLost += (_, _) => { if (!held) return; held = false; if (moved) main.View.KeepSeen(); Fit(); };
    }
    /// 1 left, 2 right, 4 above, 8 below, together at a corner; 0 is the middle.
    int Side(Point p) { double r = Math.Min(Reach, Math.Min(at.Width, at.Height) / 4); int s = 0; if (p.X < at.X + r) s |= 1; else if (p.X > at.Right - r) s |= 2; if (p.Y < at.Y + r) s |= 4; else if (p.Y > at.Bottom - r) s |= 8;
        /* the name stands in the upper left corner and stays easy to press */ if (p.X >= at.X && p.Y >= at.Y && p.X < at.X + tag.Bounds.Width && p.Y < at.Y + 26 && s != 0 && p.X > at.X + 8 && p.Y > at.Y + 8) s = 0; return s; }
    Rect Pulled(Vector d) { double l = was.X, t = was.Y, r = was.Right, b = was.Bottom; if ((side & 1) != 0) l = Math.Min(l + d.X, r - SceneView.SeenLeast.Width); if ((side & 2) != 0) r = Math.Max(r + d.X, l + SceneView.SeenLeast.Width); if ((side & 4) != 0) t = Math.Min(t + d.Y, b - SceneView.SeenLeast.Height); if ((side & 8) != 0) b = Math.Max(b + d.Y, t + SceneView.SeenLeast.Height); return new(l, t, r - l, b - t); }
    void Fit() {
        var v = main.View; IsVisible = held || !v.Game && v.Preview == null && v.Seen.Count > 0 && v.Seen[0].cam != null; if (!IsVisible || v.Seen.Count == 0) return; var (cam, r) = v.Seen[0]; if (cam == null) return; at = r; name.Text = cam.name; name.MaxWidth = Math.Max(20, r.Width - 32);
        frame.BorderBrush = held || EditorState.IsSelected(cam.gameObject) ? C.Accent : C.Line; frame.Width = r.Width + 3; frame.Height = r.Height + 3; frame.Margin = new(r.X - 1.5, r.Y - 1.5, 0, 0); tag.Margin = new(r.X, r.Y, 0, 0); hold.Width = r.Width + Reach * 2; hold.Height = r.Height + Reach * 2; hold.Margin = new(r.X - Reach, r.Y - Reach, 0, 0);
    }
}
