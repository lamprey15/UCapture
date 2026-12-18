using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Shapes;
namespace UCapture;
internal static class Icons
{
    // Original geometric line icons in a 24x24 view box; no bitmap resizing or icon font dependency.
    static readonly Dictionary<string,string> Paths=new()
    {
        ["region"]="M3,8 L3,3 L8,3 M16,3 L21,3 L21,8 M21,16 L21,21 L16,21 M8,21 L3,21 L3,16 M7,7 L17,7 L17,17 L7,17 Z",
        ["full"]="M3,4 L21,4 L21,17 L3,17 Z M8,21 L16,21 M12,17 L12,21",
        ["window"]="M3,4 L21,4 L21,20 L3,20 Z M3,9 L21,9 M6,6.5 L7,6.5 M10,6.5 L11,6.5",
        ["사각형"]="M4,4 L20,4 L20,20 L4,20 Z",
        ["화살표"]="M4,20 L20,4 M9,4 L20,4 L20,15",
        ["펜"]="M4,20 L6,14 L17,3 L21,7 L10,18 Z M6,14 L10,18 M15,5 L19,9",
        ["형광펜"]="M5,16 L15,4 L21,10 L11,21 Z M5,16 L11,21 M3,22 L18,22",
        ["텍스트 추출"]="M3,8 L3,3 L8,3 M16,3 L21,3 L21,8 M21,16 L21,21 L16,21 M8,21 L3,21 L3,16 M8,8 L16,8 M12,8 L12,17 M9,17 L15,17",
        ["텍스트"]="M4,5 L20,5 M12,5 L12,21 M8,21 L16,21",
        ["번호"]="M6,3 L18,3 L21,6 L21,18 L18,21 L6,21 L3,18 L3,6 Z M10,9 L12,7 L12,17 M9,17 L15,17",
        ["가림"]="M4,5 L20,5 L20,19 L4,19 Z M7,9 L17,9 M7,12 L17,12 M7,15 L17,15",
        ["자르기"]="M7,2 L7,17 L22,17 M2,7 L17,7 L17,22",
        ["되돌리기"]="M9,5 L3,11 L9,17 M3,11 L15,11 Q21,11 21,19",
        ["다시 실행"]="M15,5 L21,11 L15,17 M21,11 L9,11 Q3,11 3,19",
        ["복사"]="M8,8 L21,8 L21,21 L8,21 Z M3,16 L3,3 L16,3",
        ["저장"]="M4,3 L18,3 L21,6 L21,21 L3,21 L3,3 Z M7,3 L7,9 L17,9 L17,3 M7,21 L7,14 L17,14 L17,21",
        ["open"]="M3,7 L9,7 L11,10 L22,10 L19,20 L3,20 Z M3,10 L3,4 L10,4 L12,7 L20,7 L20,10",
        ["settings"]="M4,6 L20,6 M4,12 L20,12 M4,18 L20,18 M8,3 L8,9 M16,9 L16,15 M10,15 L10,21",
        ["history"]="M4,7 Q10,0 18,5 Q26,13 18,20 Q10,26 4,18 M4,2 L4,7 L9,7 M12,7 L12,13 L16,15",
        ["delete"]="M4,6 L20,6 M9,6 L9,3 L15,3 L15,6 M6,6 L7,21 L17,21 L18,6 M10,10 L10,17 M14,10 L14,17"
    };
    internal static FrameworkElement Create(string key,Brush ink,double size=22,bool inheritForeground=false)
    {
        var path=new Path {Data=Geometry.Parse(Paths.TryGetValue(key,out var data)?data:Paths["region"]),Stroke=ink,StrokeThickness=1.7,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round};
        if(inheritForeground)path.SetBinding(Shape.StrokeProperty,new System.Windows.Data.Binding("Foreground"){RelativeSource=new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.FindAncestor,typeof(System.Windows.Controls.Button),1)});
        return new System.Windows.Controls.Viewbox {Width=size,Height=size,Child=new System.Windows.Controls.Canvas {Width=24,Height=24,Children={path}},IsHitTestVisible=false};
    }
}
