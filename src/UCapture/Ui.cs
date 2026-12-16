using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;
namespace UCapture;
internal static class Ui
{
    internal static readonly Brush Accent=new SolidColorBrush(Color.FromRgb(39,95,224));
    internal static readonly FontFamily AppFont=new("Segoe UI Variable, Segoe UI, Malgun Gothic");
    internal static readonly Brush CanvasBackground=new SolidColorBrush(Color.FromRgb(244,246,249));
    internal static readonly Brush Muted=new SolidColorBrush(Color.FromRgb(104,118,140));
    internal static void Initialize(Application app){
        app.Resources.MergedDictionaries.Add(new Wpf.Ui.Markup.ThemesDictionary{Theme=Wpf.Ui.Appearance.ApplicationTheme.Light});
        app.Resources.MergedDictionaries.Add(new Wpf.Ui.Markup.ControlsDictionary());
    }
    internal static void Primary(Button button){
        if(button is Wpf.Ui.Controls.Button fluent){fluent.Appearance=Wpf.Ui.Controls.ControlAppearance.Primary;button.ClearValue(Control.BackgroundProperty);button.ClearValue(Control.ForegroundProperty);button.ClearValue(Control.BorderBrushProperty);}
    }
    internal static Style HistoryCardStyle()
    {
        var style=new Style(typeof(ListBoxItem));style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(4)));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty,new Thickness(0,0,0,8)));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Stretch));
        var border=new FrameworkElementFactory(typeof(Border));border.Name="Card";border.SetValue(Border.CornerRadiusProperty,new CornerRadius(10));border.SetValue(Border.BorderThicknessProperty,new Thickness(1));border.SetValue(Border.BorderBrushProperty,new SolidColorBrush(Color.FromRgb(225,231,241)));border.SetValue(Border.BackgroundProperty,Brushes.White);
        var presenter=new FrameworkElementFactory(typeof(ContentPresenter));presenter.SetBinding(ContentPresenter.ContentProperty,new Binding("Content"){RelativeSource=RelativeSource.TemplatedParent});presenter.SetBinding(ContentPresenter.ContentTemplateProperty,new Binding("ContentTemplate"){RelativeSource=RelativeSource.TemplatedParent});border.AppendChild(presenter);
        var template=new ControlTemplate(typeof(ListBoxItem)){VisualTree=border};
        var selected=new Trigger{Property=ListBoxItem.IsSelectedProperty,Value=true};selected.Setters.Add(new Setter(Border.BackgroundProperty,new SolidColorBrush(Color.FromRgb(235,241,255)),"Card"));selected.Setters.Add(new Setter(Border.BorderBrushProperty,Accent,"Card"));template.Triggers.Add(selected);
        var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};hover.Setters.Add(new Setter(Border.BorderBrushProperty,Accent,"Card"));template.Triggers.Add(hover);
        style.Setters.Add(new Setter(Control.TemplateProperty,template));return style;
    }
    internal static Button Add(Panel panel,string label,Action action)
    {
        var b=new Wpf.Ui.Controls.Button {Appearance=Wpf.Ui.Controls.ControlAppearance.Secondary,Content=label,Margin=new Thickness(3),MinHeight=36,FontSize=14,FontFamily=AppFont,Padding=new Thickness(12,7,12,7),CornerRadius=new CornerRadius(6)};AutomationProperties.SetName(b,label);
        b.Click+=(_,_)=>action();panel.Children.Add(b);return b;
    }
    internal static Button Tool(Panel panel,string label,string icon,Action action,bool vertical=false)
    {
        var b=Add(panel,label,action);var body=new StackPanel {Orientation=vertical?Orientation.Vertical:Orientation.Horizontal};
        body.Children.Add(Icons.Create(icon,Accent,vertical?28:20,true));body.Children.Add(new TextBlock {Text=label,Margin=vertical?new Thickness(0,7,0,0):new Thickness(7,0,0,0),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center});
        b.Content=body;b.ToolTip=label;b.Foreground=Brushes.Black;return b;
    }
}
