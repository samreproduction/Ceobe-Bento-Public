using WL=Tide.WindowsList;
namespace Tide;

// Only opt-in windows receive the adjustments. Tab privilege checks stay PC-only.
internal readonly record struct Emulation(int Top,int Right,bool Fit,double RatioW=16,double RatioH=9){
    internal string RatioLabel=>!Fit||RatioW<=0||RatioH<=0?"原始比例":$"{RatioW:0.##}:{RatioH:0.##}";
    public Int32Rect Rect(int w,int h){
        if(Top<0||Right<0||Top>2048||Right>2048||w-Right<640||h-Top<360||!WithinBudget(w,h))
            throw new InvalidDataException("请检查模拟器画面尺寸和工具栏裁边。");
        int width=w-Right,height=h-Top,x=0,y=Top;
        double target=RatioW>0&&RatioH>0?RatioW/RatioH:0;
        if(Fit&&target>0&&Math.Abs(width/(double)height-target)>.004){
            int a=Math.Min(width,(int)Math.Round(height*target)),b=Math.Min(height,(int)Math.Round(width/target));
            x=(width-a)/2;y+=(height-b)/2;width=a;height=b;
        }
        return new Int32Rect(x,y,width,height);
    }
    internal static bool WithinBudget(int w,int h)=>w>0&&h>0&&(long)w*h<=4096L*8192;
    internal static int DetectTitleBar(BitmapSource src){
        int w=src.PixelWidth,h=src.PixelHeight;
        int expectedH=(int)Math.Round(w*9d/16);
        if(w<640||h<400||h<=expectedH+16)return 0;
        if(src.Format!=PixelFormats.Bgra32&&src.Format!=PixelFormats.Pbgra32&&src.Format!=PixelFormats.Bgr32)
            src=new FormatConvertedBitmap(src,PixelFormats.Bgra32,null,0);
        int limit=Math.Min(72,h-expectedH+8);
        var buf=new byte[w*limit*4];
        src.CopyPixels(new Int32Rect(0,0,w,limit),buf,w*4,0);
        double[] fracs={0.42,0.46,0.50,0.54,0.58,0.62,0.66,0.70,0.74};
        int[] xs=fracs.Select(f=>(int)(w*f)).ToArray();
        int[] br=new int[xs.Length],bg=new int[xs.Length],bb=new int[xs.Length];
        int refRow=Math.Min(10,limit-1)*w*4;
        for(int i=0;i<xs.Length;i++){
            int at=refRow+xs[i]*4;
            bb[i]=buf[at];bg[i]=buf[at+1];br[i]=buf[at+2];
        }
        Array.Sort(br);Array.Sort(bg);Array.Sort(bb);
        int mr=br[xs.Length/2],mg=bg[xs.Length/2],mb=bb[xs.Length/2];
        if((mr+mg+mb)/3>60)return 0;
        int top=0;
        for(int y=0;y<limit;y++){
            int row=y*w*4;bool ok=true;
            foreach(int x in xs){
                int at=row+x*4;
                if(Math.Abs(buf[at]-mb)>6||Math.Abs(buf[at+1]-mg)>6||Math.Abs(buf[at+2]-mr)>6){ok=false;break;}
            }
            if(ok)top=y+1;
            else if(y>=12)break;
        }
        return top is >=24 and <=64&&h-top>=360?top:0;
    }
    internal BitmapSource Apply(BitmapSource src){
        int top=Top>0?Top:DetectTitleBar(src);
        var effective=top==Top?this:this with{Top=top};
        var r=effective.Rect(src.PixelWidth,src.PixelHeight);
        if(r.X==0&&r.Y==0&&r.Width==src.PixelWidth&&r.Height==src.PixelHeight)return src;
        var result=new CroppedBitmap(src,r);result.Freeze();return result;
    }
}

public sealed partial class Shell{
    static readonly (string Label,bool Fit,double W,double H)[] RatioPresets={
        ("原始比例（不裁切）",false,0,0),
        ("16:9（推荐，全功能识图）",true,16,9),
        ("16:10",true,16,10),
        ("21:9",true,21,9),
        ("19.5:9",true,19.5,9),
        ("20:9",true,20,9),
        ("4:3",true,4,3),
        ("3:2",true,3,2),
        ("自定义",true,-1,-1),
    };
    Emulation? emulator;
    bool GameInput(WL.Target w)=>WL.Official(w)||(emulator!=null&&w==target);
    async Task<BitmapSource?> GrabGame(WL.Target w){
        var trim=emulator;
        var reader=capture??=new GameCapture(omitBorder);
        BitmapSource? image;
        try { image=await reader.GrabAsync(w.Handle); }
        finally { if(!closed&&ReferenceEquals(reader,capture))ObserveBorderMode(reader.Mode); }
        return image!=null&&trim.HasValue?trim.Value.Apply(image):image;
    }
    void AddDisplayOptions(StackPanel v){
        var data=emulator??new Emulation(0,0,false,0,0);
        string dimensions="尚未连接";
        bool connected=target!=null&&WL.Alive(target);
        if(connected&&WL.GetClientRect(target!.Handle,out var area)){
            int w=area.r,h=area.b;
            dimensions=$"{w} × {h}";
            if(!Emulation.WithinBudget(w,h))dimensions+="   ·   超出窗口采集上限";
            else if(emulator is {} em)try{var roi=em.Rect(w,h);dimensions+=$"   →   {roi.Width} × {roi.Height}（{em.RatioLabel}）";}catch(InvalidDataException){dimensions+="   ·   请调整裁边";}
            else dimensions+=Math.Abs(w/(double)Math.Max(1,h)-16d/9)<.004?"   ·   16:9":"   ·   自定义比例";
        }
        v.Children.Add(Pair(T("游戏画面",15,Ink,true),T(dimensions,14,Skin.Accent,true)));
        v.Children.Add(WrapText("推荐 1920 × 1080 或 2560 × 1440。官方 PC 端自动连接。模拟器可自由选择比例（不裁切或居中裁切至指定比例）。",13,Sub,M(0,6,2,10)));
        var top=Input(data.Top.ToString(),"顶部裁边");top.Width=66;
        var right=Input(data.Right.ToString(),"右侧裁边");right.Width=66;
        var ratioBox=new ComboBox{Width=190,Height=28,VerticalAlignment=VerticalAlignment.Center,Margin=M(4,0,0,0)};
        foreach(var p in RatioPresets)ratioBox.Items.Add(p.Label);
        int selected=0;
        if(data.Fit&&data.RatioW>0&&data.RatioH>0){
            selected=Array.FindIndex(RatioPresets,p=>p.Fit&&p.W>0&&Math.Abs(p.W/p.H-data.RatioW/data.RatioH)<.004);
            if(selected<0)selected=RatioPresets.Length-1;
        }
        ratioBox.SelectedIndex=selected;
        var customW=Input(data.RatioW>0?data.RatioW.ToString("0.##"):"16","比例宽");customW.Width=54;
        var customH=Input(data.RatioH>0?data.RatioH.ToString("0.##"):"9","比例高");customH.Width=54;
        var customPanel=H(T("比例  ",13,Sub,false,M(10)),customW,T(" : ",13,Sub),customH);
        void SyncCustom()=>customPanel.Visibility=ratioBox.SelectedIndex==RatioPresets.Length-1?Visibility.Visible:Visibility.Collapsed;
        ratioBox.SelectionChanged+=(_,_)=>SyncCustom();
        SyncCustom();
        var msg=WrapText(emulator.HasValue?$"已适配（{emulator.Value.RatioLabel}）。切换窗口后重新设置。":"手动适配只作用于所选窗口。",12,Sub,M(0,7));
        var apply=B(emulator.HasValue?"应用设定":"启用模拟器适配",()=>{
            if(target is not {} game||!WL.Alive(game)||!WL.GetClientRect(game.Handle,out var r)||WL.Official(game))return;
            if(!int.TryParse(top.Text,out int t)||!int.TryParse(right.Text,out int x)){msg.Text="顶部与右侧裁边请输入整数像素。";return;}
            var preset=RatioPresets[Math.Clamp(ratioBox.SelectedIndex,0,RatioPresets.Length-1)];
            bool fit=preset.Fit;double rw=preset.W,rh=preset.H;
            if(preset.W<0){
                if(!double.TryParse(customW.Text,out rw)||!double.TryParse(customH.Text,out rh)||rw<=0||rh<=0||rw>100||rh>100){
                    msg.Text="自定义比例请输入大于 0 的数字（如 16 : 9 或 21 : 9）。";return;
                }
            }
            var trim=new Emulation(t,x,fit,rw,rh);
            try{_=trim.Rect(r.r,r.b);}catch(InvalidDataException e){msg.Text=e.Message;return;}
            Bind(game);emulator=trim;Track(Signal.Emulator);Nav(5);
        },Slate,Mint,33);
        apply.IsEnabled=connected&&!WL.Official(target!)&&!example;
        var clear=B("还原",()=>{Bind(target);Nav(5);},Lift,Ink,33);clear.IsEnabled=emulator.HasValue;
        var form=new WrapPanel();
        form.Children.Add(MarginOf(H(T("顶部 px  ",13),top,T("右侧 px  ",13,Sub,false,M(12)),right),M(0,0,10,5)));
        form.Children.Add(MarginOf(H(T("比例  ",13),ratioBox,customPanel),M(0,0,10,5)));
        form.Children.Add(H(apply,MarginOf(clear,M(7))));
        v.Children.Add(form);v.Children.Add(msg);
        v.Children.Add(WrapText("OCR 文字识别（含繁体）支持任意比例；部分固定坐标的全图/结算/战场识别以 16:9 最准确。请用 F5 核对，黑屏时可拖入截图。模拟器不启用管理员 Tab 辅助。",12,Sub,M(0,4)));
        v.Children.Add(Rule(12));
    }
}
