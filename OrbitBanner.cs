using System.Windows;
using System.Windows.Media;

namespace MortyTV;

public sealed class OrbitBanner:FrameworkElement
{
    protected override Size MeasureOverride(Size availableSize)
    {
        var w=double.IsInfinity(availableSize.Width)?700:availableSize.Width;
        return new Size(w,w*.315);
    }
    static SolidColorBrush Ink(string hex)=>new((Color)ColorConverter.ConvertFromString(hex));
    protected override void OnRender(DrawingContext dc)
    {
        if(ActualWidth<=0)return;
        dc.PushTransform(new ScaleTransform(ActualWidth/700,ActualHeight/220));
        dc.PushClip(new RectangleGeometry(new Rect(0,0,700,220),15,15));
        var haze=new RadialGradientBrush{Center=new Point(.74,.59),GradientOrigin=new Point(.74,.59),RadiusX=.65,RadiusY=1.55};
        haze.GradientStops.Add(new GradientStop(Ink("#469590").Color,0));
        haze.GradientStops.Add(new GradientStop(Ink("#253C5B").Color,.45));
        haze.GradientStops.Add(new GradientStop(Ink("#10142D").Color,1));
        dc.DrawRectangle(haze,null,new Rect(0,0,700,220));
        var rng=new Random(923);
        var star=Ink("#84D7FAFF");
        for(int i=0;i<320;i++){
            double radius=rng.NextDouble()*.96;
            dc.DrawEllipse(star,null,new Point(rng.Next(700),rng.Next(220)),radius,radius);
        }
        dc.PushTransform(new TranslateTransform(526,118));
        dc.PushTransform(new RotateTransform(-22));
        var glow=new RadialGradientBrush(Ink("#94FCE0").Color,Ink("#006BEACC").Color);
        dc.DrawEllipse(glow,null,new Point(),154,154);
        void Rings(bool front)
        {
            dc.PushClip(new RectangleGeometry(new Rect(-275,front?0:-65,550,65)));
            for(int i=0;i<66;i++){
                if(i>43&&i<49)continue;
                double r=114+1.6*i;
                var ink=new SolidColorBrush(Color.FromArgb((byte)(i%11==0?207:rng.Next(25,112)),183,245,243));
                dc.DrawEllipse(null,new Pen(ink,i%11==0?1.3:.85),new Point(),r,r*.174);
            }
            dc.Pop();
        }
        Rings(false);
        var globe=new RadialGradientBrush{Center=new Point(.74,.77),GradientOrigin=new Point(.74,.77),RadiusX=.864,RadiusY=.864};
        foreach(var (step,hex) in new[]{(0d,"#090A1B"),(.54,"#101732"),(.77,"#1C4665"),(.93,"#38B7BB"),(1d,"#C2FFF0")})
            globe.GradientStops.Add(new GradientStop(Ink(hex).Color,step));
        dc.DrawEllipse(globe,null,new Point(),92,92);
        Rings(true);
        dc.Pop();dc.Pop();
        double Write(string s,double x,double y,double size,string color)
        {
            var text=new FormattedText(s,System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),size,Ink(color),VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(text,new Point(x,y));return x+text.Width;
        }
        Write("ANDROID TV",37,42,13,"#95F7DE");
        var end=Write("Morty",34,60,55,"#FFFFFF");
        end=Write("TV",end,60,55,"#72F3CB");
        dc.DrawRoundedRectangle(Ink("#263F52"),new Pen(Ink("#407073"),1),new Rect(end+13,86,52,29),8,8);
        Write("2.0",end+26,89,16,"#A6F7E5");
        Write("Новая оболочка",38,143,20,"#D0D9F0");
        dc.Pop();dc.Pop();
    }
}
