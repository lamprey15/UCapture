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
    internal static readonly Brush CanvasBackground=new SolidColorBrush(Color.FromRgb(235,240,247));
    internal static readonly Brush Muted=new SolidColorBrush(Color.FromRgb(104,118,140));
    internal static Style ButtonStyle()
    {
        var style=new Style(typeof(Button));
        style.Setters.Add(new Setter(Control.FontSizeProperty,14.0));
        style.Setters.Add(new Setter(Control.FontFamilyProperty,AppFont));
        style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(12,8,12,8)));
        style.Setters.Add(new Setter(Control.BackgroundProperty,Brushes.White));
        style.Setters.Add(new Setter(Control.ForegroundProperty,new SolidColorBrush(Color.FromRgb(36,49,70))));
        style.Setters.Add(new Setter(Control.BorderBrushProperty,new SolidColorBrush(Color.FromRgb(217,224,237))));
        style.Setters.Add(new Setter(Control.BorderThicknessProperty,new Thickness(1)));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Center));
        style.Setters.Add(new Setter(Control.VerticalContentAlignmentProperty,VerticalAlignment.Center));
        var border=new FrameworkElementFactory(typeof(Border));
        border.Name="Chrome";border.SetValue(Border.CornerRadiusProperty,new CornerRadius(7));
        border.SetBinding(Border.BackgroundProperty,new Binding("Background"){RelativeSource=RelativeSource.TemplatedParent});
        border.SetBinding(Border.BorderBrushProperty,new Binding("BorderBrush"){RelativeSource=RelativeSource.TemplatedParent});
        border.SetBinding(Border.BorderThicknessProperty,new Binding("BorderThickness"){RelativeSource=RelativeSource.TemplatedParent});
        border.SetBinding(Border.PaddingProperty,new Binding("Padding"){RelativeSource=RelativeSource.TemplatedParent});
        var content=new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetBinding(ContentPresenter.ContentProperty,new Binding("Content"){RelativeSource=RelativeSource.TemplatedParent});
        content.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);
        content.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);border.AppendChild(content);
        var template=new ControlTemplate(typeof(Button)){VisualTree=border};
        var hover=new Trigger {Property=UIElement.IsMouseOverProperty,Value=true};hover.Setters.Add(new Setter(Border.BorderBrushProperty,Accent,"Chrome"));template.Triggers.Add(hover);
        var pressed=new Trigger {Property=Button.IsPressedProperty,Value=true};pressed.Setters.Add(new Setter(UIElement.OpacityProperty,.75,"Chrome"));template.Triggers.Add(pressed);
        var disabled=new Trigger {Property=UIElement.IsEnabledProperty,Value=false};disabled.Setters.Add(new Setter(UIElement.OpacityProperty,.4,"Chrome"));template.Triggers.Add(disabled);
        var focus=new Trigger {Property=UIElement.IsKeyboardFocusedProperty,Value=true};focus.Setters.Add(new Setter(Border.BorderBrushProperty,Accent,"Chrome"));template.Triggers.Add(focus);
        style.Setters.Add(new Setter(Control.TemplateProperty,template));return style;
    }
    internal static Style HistoryCardStyle()
    {
        var style=new Style(typeof(ListBoxItem));style.Setters.Add(new Setter(Control.PaddingProperty,new Thickness(4)));
        style.Setters.Add(new Setter(FrameworkElement.MarginProperty,new Thickness(0,0,0,4)));
        style.Setters.Add(new Setter(Control.HorizontalContentAlignmentProperty,HorizontalAlignment.Stretch));
        var border=new FrameworkElementFactory(typeof(Border));border.Name="Card";border.SetValue(Border.CornerRadiusProperty,new CornerRadius(8));border.SetValue(Border.BorderThicknessProperty,new Thickness(1));border.SetValue(Border.BorderBrushProperty,new SolidColorBrush(Color.FromRgb(225,231,241)));border.SetValue(Border.BackgroundProperty,Brushes.White);
        var presenter=new FrameworkElementFactory(typeof(ContentPresenter));presenter.SetBinding(ContentPresenter.ContentProperty,new Binding("Content"){RelativeSource=RelativeSource.TemplatedParent});presenter.SetBinding(ContentPresenter.ContentTemplateProperty,new Binding("ContentTemplate"){RelativeSource=RelativeSource.TemplatedParent});border.AppendChild(presenter);
        var template=new ControlTemplate(typeof(ListBoxItem)){VisualTree=border};
        var selected=new Trigger{Property=ListBoxItem.IsSelectedProperty,Value=true};selected.Setters.Add(new Setter(Border.BackgroundProperty,new SolidColorBrush(Color.FromRgb(235,241,255)),"Card"));selected.Setters.Add(new Setter(Border.BorderBrushProperty,Accent,"Card"));template.Triggers.Add(selected);
        var hover=new Trigger{Property=UIElement.IsMouseOverProperty,Value=true};hover.Setters.Add(new Setter(Border.BorderBrushProperty,Accent,"Card"));template.Triggers.Add(hover);
        style.Setters.Add(new Setter(Control.TemplateProperty,template));return style;
    }
    internal static Button Add(Panel panel,string label,Action action)
    {
        var b=new Button {Content=label,Margin=new Thickness(3),MinHeight=38};AutomationProperties.SetName(b,label);
        void Fade(double value){if(SystemParameters.ClientAreaAnimation)b.BeginAnimation(UIElement.OpacityProperty,new DoubleAnimation(value,TimeSpan.FromMilliseconds(120)));else b.Opacity=value;}
        b.MouseEnter+=(_,_)=>Fade(.94);b.MouseLeave+=(_,_)=>Fade(1);
        b.Click+=(_,_)=>action();panel.Children.Add(b);return b;
    }
    internal static Button Tool(Panel panel,string label,string icon,Action action,bool vertical=false)
    {
        var b=Add(panel,label,action);var body=new StackPanel {Orientation=vertical?Orientation.Vertical:Orientation.Horizontal};
        body.Children.Add(Icons.Create(icon,Accent,vertical?28:20,true));body.Children.Add(new TextBlock {Text=label,Margin=vertical?new Thickness(0,7,0,0):new Thickness(7,0,0,0),VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center});
        b.Content=body;b.ToolTip=label;b.Foreground=Brushes.Black;return b;
    }
}
