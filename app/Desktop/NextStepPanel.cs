using BG=Tide.BossGuide;
namespace Tide;

public sealed partial class Shell
{
    bool nextStepOpen=true;
    readonly Border nextStepHost=new();
    readonly StackPanel nextStepBody=new();
    readonly TextBlock nextStepStamp=T("",11,Muted);

    static readonly string[] CoreJobs={"先锋","近卫","重装","狙击","术师","医疗","辅助","特种"};
    static readonly (string Name,string Job,string Why)[] PriorityOps={
        ("维什戴尔","狙击","高泛用清場／對空核心"),
        ("伊内丝","先锋","回費＋反隱＋減速多合一"),
        ("玛恩纳","近卫","主力決戰爆發"),
        ("逻各斯","术师","法傷核心／清雜"),
        ("酒神","辅助","誘導／控制關鍵對策"),
        ("银灰","近卫","反隱＋遠程爆發"),
        ("麒麟R夜刀","特种","快活切人／救急"),
        ("缄默德克萨斯","特种","快活控場／破局"),
        ("纯烬艾雅法拉","医疗","元素奶／高難續航"),
        ("涤火杰西卡","重装","承傷＋補輸出"),
        ("古米","重装","低費奶盾過渡"),
    };

    void InitNextStep()
    {
        nextStepOpen=db.Setting("nextstep-open","1")=="1";
        BuildNextStepChrome();
        RefreshNextStep();
    }

    void BuildNextStepChrome()
    {
        nextStepHost.Child=null;
        if(!nextStepOpen)
        {
            nextStepHost.Width=32;
            nextStepHost.Margin=M(0,9,6,8);
            nextStepHost.Background=C(Skin.Surface);
            nextStepHost.BorderBrush=C(ExpeditionSkin.Alpha(Alloy,"55"));
            nextStepHost.BorderThickness=M(1);
            nextStepHost.CornerRadius=new CornerRadius(8);
            var expand=new Button{
                Content=new TextBlock{
                    Text="‹\n即\n時\n建\n議",
                    FontSize=12,
                    FontWeight=FontWeights.Bold,
                    Foreground=C(Mint),
                    TextAlignment=TextAlignment.Center,
                    LineHeight=18,
                },
                Background=Brushes.Transparent,
                BorderThickness=M(0),
                Cursor=Cursors.Hand,
                VerticalAlignment=VerticalAlignment.Stretch,
                HorizontalAlignment=HorizontalAlignment.Stretch,
                ToolTip="展開即時建議側欄",
            };
            expand.Click+=(_,_)=>{
                nextStepOpen=true;
                db.Set("nextstep-open","1");
                BuildNextStepChrome();
                RefreshNextStep();
            };
            nextStepHost.Child=expand;
            return;
        }

        nextStepHost.Width=276;
        nextStepHost.Margin=M(0,9,10,8);
        nextStepHost.Background=C(Skin.Surface);
        nextStepHost.BorderBrush=C(ExpeditionSkin.Alpha(Alloy,"66"));
        nextStepHost.BorderThickness=M(1);
        nextStepHost.CornerRadius=new CornerRadius(10);

        var collapse=B("收起 ›",()=>{
            nextStepOpen=false;
            db.Set("nextstep-open","0");
            BuildNextStepChrome();
        },"Transparent",Sub,26,null,8);
        collapse.Padding=M(6,0,6,0);
        collapse.ToolTip="折疊即時建議側欄";

        var reread=B("F5 重讀",()=>{_=Capture(true);},Slate,Mint,26,null,8);
        reread.Padding=M(8,0,8,0);

        var header=new Border{
            Padding=M(10,8,8,7),
            BorderBrush=C(ExpeditionSkin.Alpha(Alloy,"44")),
            BorderThickness=M(0,0,0,1),
            Child=Pair(
                V(T("即時建議",14,Ink,true),nextStepStamp),
                H(reread,MarginOf(collapse,M(4,0,0,0)))
            )
        };

        var scroller=new ScrollViewer{
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
            Padding=M(10,8,10,10),
            Content=nextStepBody,
        };
        nextStepHost.Child=Area(header,scroller,new Border());
    }

    static string NextStepToTrad(string text)
    {
        return text
            .Replace("紧急作战","緊急作戰").Replace("诡意行商","詭意行商").Replace("秘境行商","秘境行商")
            .Replace("安全的角落","安全的角落").Replace("不期而遇","不期而遇").Replace("失与得","失與得")
            .Replace("得偿所愿","得償所願").Replace("险路恶敌","險路惡敵").Replace("险路尽头","險路盡頭")
            .Replace("狭路相逢","狹路相逢").Replace("思维边界","思維邊界").Replace("去伪存真","去偽存真")
            .Replace("先鋒","先鋒").Replace("先锋","先鋒").Replace("近卫","近衛").Replace("重装","重裝")
            .Replace("狙击","狙擊").Replace("术师","術師").Replace("医疗","醫療").Replace("辅助","輔助")
            .Replace("特种","特種").Replace("作战","作戰");
    }

    void RefreshNextStep(Reading? latest=null)
    {
        if(!nextStepOpen)return;
        nextStepBody.Children.Clear();
        nextStepStamp.Text="更新於 "+DateTime.Now.ToString("HH:mm:ss");

        var r=run;
        var map=latest?.Map??reading?.Map??r.Map;
        int floor=map?.floor is >0?map.floor:latest?.Floor is >0?latest.Floor:r.Floor;
        int? hope=DraftGuide.Hope(r);
        int? gold=LunchCoach.Gold(r);
        int? life=LunchCoach.Life(r);
        var members=BG.Members(r).ToArray();
        int e2=members.Count(m=>BG.Rank(r,m)==2);
        int e1=members.Count(m=>BG.Rank(r,m)==1);
        int unverified=members.Count(m=>BG.Rank(r,m)<0);
        var relics=r.Bag.Where(g=>!g.used&&RelicBridge.Candidate(g)).ToArray();

        // 1. Status summary card
        var statusCard=new Border{
            Background=C(ExpeditionSkin.Alpha(Skin.Deep,"AA")),
            BorderBrush=C(ExpeditionSkin.Alpha(Alloy,"44")),
            BorderThickness=M(1),
            CornerRadius=new CornerRadius(7),
            Padding=M(9,7,9,7),
            Margin=M(0,0,0,9),
            Child=V(
                T((floor>0?Catalog.AreaName(floor):"未定位樓層")+"  ·  "+Catalog.Theme,12,Mint,true),
                T($"希望 {hope?.ToString()??"待核"}   源石錠 {gold?.ToString()??"待核"}   生命 {life?.ToString()??"待核"}",12,Ink,false,M(0,4,0,0)),
                T($"陣容 {members.Length} 人（精二 {e2} / 精一 {e1} / 待核 {unverified}）",11,Sub,false,M(0,3,0,0)),
                T($"已錄藏品 {relics.Length} 件",11,Sub,false,M(0,2,0,0))
            )
        };
        nextStepBody.Children.Add(statusCard);

        // 2. Route recommendations
        nextStepBody.Children.Add(T("下一步路線推薦",12,Amber,true,M(0,2,0,4)));
        var nodes=map?.nodes?.Where(n=>!string.IsNullOrWhiteSpace(n.type)&&n.type is not ("未知" or "起点" or "空节点")).ToList();
        if(nodes==null||nodes.Count==0)
        {
            nextStepBody.Children.Add(WrapText("尚未讀到地圖節點。切回遊戲地圖畫面按 F5 自動分析。",11,Sub,M(0,0,0,8)));
        }
        else
        {
            var rankedNodes=nodes.Select(n=>n.type).Distinct()
                .Select(type=>{
                    var (score,reason)=ScoreNode(type,life,gold,hope,e2,e1+unverified,relics.Length);
                    return (type,score,reason);
                })
                .OrderByDescending(x=>x.score)
                .Take(3)
                .ToArray();

            for(int i=0;i<rankedNodes.Length;i++)
            {
                var item=rankedNodes[i];
                var row=new Border{
                    Background=C(ExpeditionSkin.Alpha(i==0?Mint:Skin.Deep,i==0?"1A":"66")),
                    BorderBrush=C(ExpeditionSkin.Alpha(i==0?Mint:Alloy,i==0?"66":"33")),
                    BorderThickness=M(1),
                    CornerRadius=new CornerRadius(6),
                    Padding=M(8,5,8,5),
                    Margin=M(0,0,0,5),
                    Child=V(
                        T($"{i+1}. {NextStepToTrad(item.type)}",12,i==0?Mint:Ink,true),
                        WrapText(item.reason,11,Sub,M(0,2,0,0))
                    )
                };
                nextStepBody.Children.Add(row);
            }
        }

        // 3. Operator draft / promotion recommendations
        nextStepBody.Children.Add(T("推薦後續抓取／進階幹員",12,Amber,true,M(0,8,0,4)));
        var recs=RecommendOperators(r,members,relics,hope);
        foreach(var rec in recs)
        {
            var row=new Border{
                Background=C(ExpeditionSkin.Alpha(Skin.Deep,"88")),
                BorderBrush=C(ExpeditionSkin.Alpha(rec.Promote?Amber:Alloy,"55")),
                BorderThickness=M(1),
                CornerRadius=new CornerRadius(6),
                Padding=M(8,5,8,5),
                Margin=M(0,0,0,5),
                Child=V(
                    T((rec.Promote?"▲ 進階 ":"＋ 抓取 ")+rec.Name+"  ·  "+NextStepToTrad(rec.Job),12,rec.Promote?Amber:Ink,true),
                    WrapText(rec.Reason,11,Sub,M(0,2,0,0))
                )
            };
            nextStepBody.Children.Add(row);
        }

        // 4. Alerts / unverified items
        var tips=new List<string>();
        if(members.Length==0)tips.Add("尚未錄入幹員：停在編隊頁按 F5 自動匯入。");
        else if(unverified>0)tips.Add($"有 {unverified} 位幹員精英階段待核。");
        if(relics.Length==0)tips.Add("尚未錄入藏品：開啟持有頁按 F5 即可連動推薦。");
        if(hope==null)tips.Add("希望尚未核對，建議確認目前希望數。");
        if(tips.Count>0)
        {
            nextStepBody.Children.Add(T("待核對提醒",12,Sub,true,M(0,8,0,3)));
            foreach(var tip in tips)
                nextStepBody.Children.Add(WrapText("• "+tip,11,Muted,M(0,0,0,2)));
        }
    }

    static (int Score,string Reason) ScoreNode(string type,int? life,int? gold,int? hope,int e2,int nonE2,int relicCount)
    {
        bool lowLife=life is <=2;
        bool rich=gold is >=10;
        bool poor=gold is <5;
        bool strong=e2>=2&&!lowLife;
        return type switch{
            "诡意行商" or "秘境行商" => rich
                ?(95,"源石錠充足，優先購買關鍵藏品／希望")
                :poor?(30,"源石錠偏少，建議先累積經濟"):(65,"可進場查看低價藏品或希望"),
            "安全的角落" => lowLife
                ?(98,"血量偏低，優先回血保命或進階主力")
                :nonE2>=2?(82,"有多名精一／待核幹員，可進階強化戰力"):(60,"穩定過渡，補充資源"),
            "紧急作战" => strong
                ?(92,"精二陣容已成型，搶高收益與額外希望")
                :lowLife?(25,"目前血量吃緊，慎選緊急作戰"):(58,"戰力尚可，評估自身對策後再進"),
            "得偿所愿" => (86,"穩定取得希望／藏品或免費進階"),
            "不期而遇" => (76,"高彈性事件節點，有機會拿關鍵藏品"),
            "失与得" => relicCount>0?(72,"已有藏品可交換，賭高階核心"):(52,"藏品較少，交換收益有限"),
            "思维边界" or "去伪存真" => (74,"調整思緒與負荷，為高難路線鋪路"),
            "先行一步" => (68,"探路兼補資源，適合靈活轉線"),
            "险路恶敌" or "险路尽头" => (50,"關底關鍵戰，建議先確認精二與對策位"),
            "狭路相逢" => strong?(70,"陣容強度夠，可拚額外獎勵"):(42,"單挑／特殊條件關，謹慎進入"),
            "作战" => (64,"常規穩定推進，累積希望與經驗"),
            _ => (50,"依當前路線與資源靈活選擇"),
        };
    }

    static List<(string Name,string Job,string Reason,bool Promote)> RecommendOperators(Run r,string[] members,Goods[] relics,int? hope)
    {
        var list=new List<(string,string,string,bool)>();
        var ownedSet=members.Select(BG.Identity).ToHashSet(StringComparer.Ordinal);
        var jobCounts=CoreJobs.ToDictionary(j=>j,_=>0);
        foreach(var m in members)
        {
            if(BG.Actors.TryGetValue(m,out var a)&&jobCounts.ContainsKey(a.job))
                jobCounts[a.job]++;
        }

        // Relic-boosted jobs from held relic descriptions.
        var relicJobs=new HashSet<string>(StringComparer.Ordinal);
        foreach(var g in relics)
        {
            var meta=RelicBridge.Match(g);
            if(meta==null)continue;
            string desc=meta.Name;
            foreach(var j in CoreJobs)
                if(desc.Contains(j,StringComparison.Ordinal))relicJobs.Add(j);
        }

        // First: recommend promoting owned E1 6-star / high-priority operators to E2.
        foreach(var m in members)
        {
            if(list.Count>=2)break;
            if(!BG.Actors.TryGetValue(m,out var actor))continue;
            if(BG.Rank(r,m)==1&&BG.Top(actor)>=2&&actor.stars>=6)
            {
                string hopeNote=hope is >=3?"（希望充足）":hope is <3?"（需先存希望）":"";
                list.Add((m,actor.job,"目前已精一，優先進階精二解鎖完整上限"+hopeNote,true));
            }
        }

        // Second: recommend missing core/meta operators weighted by missing job + relic synergy.
        var candidates=PriorityOps
            .Where(p=>BG.Actors.ContainsKey(p.Name)&&!ownedSet.Contains(BG.Identity(p.Name)))
            .Select(p=>{
                int score=0;
                int cnt=jobCounts.TryGetValue(p.Job,out var c)?c:0;
                if(cnt==0)score+=40;
                else if(cnt==1)score+=15;
                if(relicJobs.Contains(p.Job))score+=25;
                string why=p.Why;
                if(cnt==0)why="補缺職業 · "+why;
                if(relicJobs.Contains(p.Job))why="藏品聯動 · "+why;
                return (p.Name,p.Job,why,score);
            })
            .OrderByDescending(x=>x.score)
            .ToArray();

        foreach(var c in candidates)
        {
            if(list.Count>=4)break;
            list.Add((c.Name,c.Job,c.why,false));
        }

        if(list.Count==0)
            list.Add(("暫無缺口","編隊","目前主力陣容齊全，可依藏品彈性補位",false));
        return list;
    }
}
