using System;
using Drawing=System.Drawing;
namespace UCapture;
internal static class CaptureGeometry {
    internal static Drawing.Rectangle Selection(int x1,int y1,int x2,int y2,Drawing.Rectangle bounds){
        int left=Math.Clamp(Math.Min(x1,x2),bounds.Left,bounds.Right),top=Math.Clamp(Math.Min(y1,y2),bounds.Top,bounds.Bottom);
        int right=Math.Clamp(Math.Max(x1,x2),bounds.Left,bounds.Right),bottom=Math.Clamp(Math.Max(y1,y2),bounds.Top,bounds.Bottom);
        return Drawing.Rectangle.FromLTRB(left,top,right,bottom);
    }
}
