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
    // 薩卡茲 擬態學者／無相遇 實戰高頻抓位（整理自 replays.json 仙術杯#7 / 貓火杯 + NGA/B站共識）
    static readonly (string Name,string Job,string Why)[] SarkazMimicOps={
        ("酒神","辅助","擬態無相遇核心開局／控場上船"),
        ("空弦","狙击","高初動／對付 5 結局道中與小怪"),
        ("琳琅诗怀雅","特种","精二大幅緩解三層生存與費用壓力"),
        ("玛恩纳","近卫","泛用決戰輸出／潰亂魔典主力"),
        ("寻澜","先锋","貓火杯／仙術杯高頻補費銜接"),
        ("逻各斯","术师","授法與末戰法傷核心"),
        ("水月","特种","接舷戰／終戰群攻控制"),
        ("伊内丝","先锋","反隱＋減速＋回費萬用對策"),
        ("新约能天使","狙击","仙術杯高頻爆發主力"),
        ("Mon3tr","医疗","高難續航／單核承傷"),
        ("凯尔希","医疗","穩健開局與真實傷害"),
        ("可露希尔","先锋","擬態學者分隊常見開局"),
        ("深海色","辅助","不容拒絕／朝謁低希望工具位"),
        ("梅","狙击","低希望減速對空過渡"),
        ("休谟斯","近卫","低希望前排過渡"),
        ("古米","重装","低希望奶盾過渡"),
    };
    static readonly (string Bv,string Label)[] MimicReplays={
        // === Sidereum-Caelum（合集＋教程）===
        ("BV14da96jEgJ","[SC合集] 薩卡茲擬態無相遇（107P）"),
        ("BV1bZVk66Eq3","[SC攻略] 擬態無相遇總攻略（1:13:13）"),
        ("BV1DjFtzLEED","[SC教程] 擬態酒瑪弦貓#2 奎隆停駐"),
        ("BV1BNkRBdEkt","[SC教程] 擬態酒瑪弦貓 公式化"),
        ("BV1VGEozjE39","[SC路線] 教你規劃高收益路線"),
        ("BV1PFBnBtEJc","[SC雜談] 美願為何是劣質過藏"),
        ("BV1dwJw6EEry","[SC合集] 薩卡茲重輔（43P）"),
        ("BV1iRknz5Ey3","[SC合集] 薩卡茲點刺（32P）"),
        ("BV1Ar1zzmEAs","[SC合集] 薩卡茲近鋒（8P）"),
        ("BV1vfyczoENe","[SC合集] 薩卡茲術特（7P）"),
        ("BV1jjF1zuE5S","[SC合集] 薩卡茲魂靈護送（6P）"),
        ("BV1ny4k64EKP","[SC合集] 薩卡茲藍圖（2P）"),
        ("BV1GjmMBhEKA","[SC合集] 薩卡茲博聞廣記（3P）"),
        ("BV13sxS68ESN","[SC合集] 集成戰略比賽合集（11P）"),
        ("BV1DnqgBuEHH","[SC合集] 混五杯（4P）"),
        ("BV1AWKL6eEhe","[SC合集] 界園天師府（10P）"),
        ("BV1Rso8Y4ET2","[SC演示] N18 爭議頻發 少藏安潔軸"),
        // === -红骚鲫鱼-（N18 245 擬態無相遇全局自存 19 部）===
        ("BV16Gz7B1EZF","[紅騷#38] 擬態無相遇 245 超大蛋"),
        ("BV14kk4BoE8q","[紅騷#37] 擬態無相遇 無漏混亂超大蛋"),
        ("BV1jmi1ByEKm","[紅騷#36] 擬態無相遇 混亂四五超大蛋"),
        ("BV1pkqcBPEb7","[紅騷#35] 擬態無相遇 無漏混亂超大蛋"),
        ("BV1K4vtBGEpH","[紅騷#34] 擬態無相遇 無漏混亂超大蛋"),
        ("BV1NpvWBbEAE","[紅騷#33] 擬態無相遇 滾動混亂超大蛋"),
        ("BV1V1vvBGE8p","[紅騷#32] 擬態無相遇 無漏混亂超大蛋"),
        ("BV1h8BCBKEsJ","[紅騷#31] 擬態無相遇 滾動混亂無漏"),
        ("BV1jTBqBoEBE","[紅騷#30] 擬態無相遇 混亂超大蛋"),
        ("BV1dkBYBjEpw","[紅騷#29] 擬態無相遇 5部署混亂超大蛋"),
        ("BV1LkBdB1EDT","[紅騷#28] 擬態無相遇 混亂超大蛋"),
        ("BV1HHB7B1Es5","[紅騷#27] 擬態無相遇 245 超大蛋"),
        ("BV1i8qrBeEAT","[紅騷#23] 擬態無相遇 無漏混亂超大蛋"),
        ("BV11sqBBgENc","[紅騷#22] 擬態無相遇 混亂超大蛋"),
        ("BV1vbmzBXEzy","[紅騷#21] 擬態無相遇 245 超大蛋"),
        ("BV15bmzBXEoh","[紅騷#20] 擬態無相遇 245 超大蛋"),
        ("BV18JmSBzE7y","[紅騷#19] 擬態無相遇 245 超大蛋"),
        ("BV1Nj2UBfEaC","[紅騷#18] 擬態無相遇 混亂超大蛋"),
        ("BV1n9SBBeEuv","[紅騷#17] 擬態無相遇 245 超大蛋"),
        ("BV15MSEBeEQr","[紅騷#16] 擬態無相遇 245 超大蛋"),
        ("BV1htSVBLEje","[紅騷#15] 擬態無相遇 混亂超大蛋"),
        ("BV1XfSuBqEJ9","[紅騷#14] 擬態無相遇 初見混亂超大蛋"),
        ("BV1rgUaB1Eo3","[紅騷#13] 擬態無相遇 245 連打"),
        ("BV1YwU7BRE3E","[紅騷#12] 擬態無相遇 245 超大蛋"),
        ("BV14YCbBvEhV","[紅騷#11] 擬態無相遇 無漏超大蛋"),
        ("BV1ZjkiBiEhg","[紅騷#10] 擬態無相遇 245 超大蛋"),
        ("BV1PvkXBbEP1","[紅騷#9] 擬態無相遇 245 超大蛋"),
        ("BV1AV2gB7EAX","[紅騷#8] 擬態無相遇 245 超大蛋"),
        ("BV1vU1xByErh","[紅騷#7] 擬態無相遇 245 超大蛋"),
        ("BV18F14BTEHc","[紅騷#6] 擬態無相遇 245 超大蛋"),
        ("BV1VayXB7ESk","[紅騷#5] 擬態無相遇 245 超大蛋"),
        ("BV1oB1gBKECJ","[紅騷#4] 擬態無相遇 245 超大蛋"),
        ("BV1Gmy4B3E2v","[紅騷#2] 擬態無相遇 被迫小蛋"),
        ("BV1tyyrBzEuW","[紅騷#1] 擬態無相遇 245 超大蛋"),
        // === -红骚鲫鱼-（其他肉鴿全局 9 部）===
        ("BV1UXyiBZE5Q","[紅騷#3] 界園 N15 花團錦簇電弧開"),
        ("BV1dmRMB9ESi","[紅騷直播] 狙醫死仇異凱開 245 解說"),
        ("BV18bB8BbEt3","[紅騷#26] 藍圖死仇 245 超大蛋"),
        ("BV13yq1B6E2S","[紅騷#25] 藍圖死仇 245 超大蛋"),
        ("BV1Gyq1B6EwM","[紅騷#24] 藍圖死仇 245 超大蛋"),
        ("BV1XdcozNEVc","[紅騷#42] 界園 N18 役群獸天師府"),
        ("BV1wKPLzuET2","[紅騷#41] 界園 N18 役群獸 97 分速通"),
        ("BV1RuAqzQE57","[紅騷#40] 界園 N18 役群獸 108 分"),
        ("BV1C6ziBuESv","[紅騷#39] 界園 N18 溯承形天師府"),
        // === replays.json 內建（仙術杯#7／貓火杯／明久 23 部）===
        ("BV1kYBxBgEzV","擬態無相遇 · 貓火杯（4 段抓位）"),
        ("BV1jpgmzuEP8","擬態 · 仙術杯#7 決賽（酒神/空弦）"),
        ("BV1EUKNz2EUb","擬態 · 仙術杯#7 day7（酒神/新約）"),
        ("BV1fpN8z2Eym","擬態 · 仙術杯#7 day3（酒神/水月）"),
        ("BV1o1MszTExo","擬態 · 仙術杯#7 day1（新約/Mon3tr）"),
        ("BV1iFmLBsEqR","擬態 · 維什戴爾 245 死仇"),
        ("BV1m45E6qEiM","擬態 · 凱爾希 245 連打"),
        ("BV1CrRdBPEwZ","擬態 · 可露希爾 245 死仇"),
        ("BV16k5E64EKm","擬態 · 可露希爾 245 第二局"),
        ("BV16pLU61EwE","擬態 · 凱爾希 245 超大蛋"),
        ("BV1XydMBSEMf","擬態 · 凱爾希 24 奇觀奎隆"),
        ("BV1DSNWesETB","擬態 · 迷迭香 235 連打"),
        ("BV11HNC61EP3","無相遇 · 點刺酒神 245"),
        ("BV1uGRiBpEGG","無相遇 · 點刺可露希爾 245"),
        ("BV12U9ZBVE6J","無相遇 · 點刺凱爾希 24"),
        ("BV1J2RYBaEJf","無相遇 · 點刺凱爾希 24（四不期）"),
        ("BV1MvMQ6SEJQ","無相遇 · 點刺安潔莉娜 無漏超大蛋"),
        ("BV19dBDBhEdG","無相遇 · 點刺迷迭香 245"),
        ("BV1ctVB61EP6","無相遇 · 點刺焰狐龍梓蘭 245"),
        ("BV1dxr3BbEgM","無相遇 · 專業酒神 245"),
        ("BV1HKGY6hEtH","無相遇 · 博聞凱爾希 245"),
        ("BV1uEBABHEJm","無相遇 · 遠程維什戴爾 245"),
        ("BV1hV5x68EV3","無相遇 · 突擊可露希爾 245"),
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

        // 4. Sarkaz Mimic / no-encounter reference replays
        if(Catalog.Sarkaz)
        {
            nextStepBody.Children.Add(T("擬態／無相遇 實戰錄像（B 站）",12,Amber,true,M(0,8,0,4)));
            foreach(var rep in MimicReplays)
            {
                string url="https://www.bilibili.com/video/"+rep.Bv;
                var linkBtn=B(rep.Label+" ↗",()=>Link(url),"Transparent",Mint,24,null,8);
                linkBtn.HorizontalContentAlignment=HorizontalAlignment.Left;
                linkBtn.Padding=M(2,0,2,0);
                linkBtn.ToolTip=url;
                nextStepBody.Children.Add(linkBtn);
            }
        }

        // 5. Alerts / unverified items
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
        var pool=Catalog.Sarkaz?SarkazMimicOps:PriorityOps;
        var candidates=pool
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
