using System;
using UnityEngine;
using static StudentGrowth.AutumnDayLife;

namespace StudentGrowth
{
    public static partial class SummerStory
    {
        static readonly string[] Subjects={"语文摘抄","数学练习","英语跟读"};
        static (string,string) If(bool yes,string key,string label)=>yes?(key,label):default;
        static SummerStoryBeat CloseDayPage()=>new SummerStoryBeat{closeDialogue=true};
        static SummerStoryBeat AtDayPlace(string where)=>new SummerStoryBeat{destination=where};
        static SummerStoryBeat MorningPage(AutumnDailyRecord d)=>Say("手账",
            "早饭后照常上课。我可以在想玩的那一段把手账合上。"+(d.day>1?"昨晚收起来的东西都还在原处。":""),
            ("dBell","普通课照常，放学到校门"),("dRecess","下节课间停一下"),("dLunch","到午休再停"),("dClose","先不走"));
        static SummerStoryBeat DayWork(GameSessionState s,string note=""){
            var d=D(s);string result="";
            for(int i=0;i<3;i++){
                var q=Unfinished(d,i);if(q==null)continue;
                int done=i==0?q.copy:i==1?q.maths:q.english;
                result+=(result==""?"":"\n")+(q.day<d.day?"前次留下的":"今天的")+Subjects[i]+(done==0?"还没动笔。":"停在铅笔画的记号旁。");
            }
            return Say("作业本",note+(result==""?"已经收好今天的功课。":result),
                If(Unfinished(d,0)!=null,"dW0","翻到摘抄"),If(Unfinished(d,1)!=null,"dW1","翻到数学"),
                If(Unfinished(d,2)!=null,"dW2","翻到英语"),("dClose","合上，保留现在的页"));
        }
        static void OfferDaily(GameSessionState s,string id,string a,SummerStoryBeat b){
            if(!Offer(s)||Active(s)||s.locationState?.currentLocationId!="location_home"||a!=""&&a!=GrowthRelay.Advance||
                id!=Desk&&id!=Rest||b==null||b.closeDialogue)return;
            bool empty=b.choices.Length==0;
            var keys=new string[empty?2:b.choices.Length+1];var words=new string[keys.Length];
            keys[0]=Enter;words[0]=D(s)==null?"翻到普通上学日":"接着过自己的上学日";
            Array.Copy(b.choices,0,keys,1,b.choices.Length);Array.Copy(b.options,0,words,1,b.options.Length);
            if(empty){keys[1]="quietExit";words[1]="先合上日历，自己安排";}
            b.choices=keys;b.options=words;
        }
        static bool TryAutumnDay(GameSessionState s,string id,string a,out SummerStoryBeat b){
            b=null;bool home=s.locationState?.currentLocationId=="location_home";
            if(a==Enter&&home&&(id==Desk||id==Rest)&&Offer(s)){
                var journal=s.summerChallenge.dailyLife??(s.summerChallenge.dailyLife=new AutumnDailyRecord());
                journal.open=true;Touch(journal);b=Period(journal)==0?MorningPage(journal):Say("手账","接着上次夹住的这一页。",("dClose","收起来"));return true;
            }
            if(!Active(s))return false;
            var d=D(s);int phase=Period(d);
            bool bed=home&&id==Rest, desk=home&&id==Desk, school=s.locationState?.currentLocationId==CampusSchoolWalk.SchoolId;
            bool classDesk=school&&id==ClassDesk,wall=school&&id==AutumnDayLife.Wall,gate=school&&id==AutumnDayLife.Gate;
            bool carry=home||d.inBag;bool close=a=="dClose";
            if(close){b=CloseDayPage();return true;}
            if((bed||desk)&&a=="dPause"){d.open=false;Touch(d);b=Say("手账","这一天夹好书签。原来的季节安排仍在日历上。");return true;}
            if((bed||desk||classDesk)&& (a=="dBell"&&phase<3||a=="dLunch"&&phase<2||a=="dRecess"&&phase==0)){
                int at=a=="dBell"?Bell:a=="dLunch"?Lunch:Recess;TakeOver(d,at);b=AtDayPlace(at==Bell?"school":ClassroomDest);return true;
            }
            if((bed||desk)&&phase==0&&a=="dPlan"){b=MorningPage(d);return true;}
            if((bed||desk||classDesk)&& (a=="dBook"||a=="dNextPage"||a=="dReread"||a=="dBag"||a=="dBedside")){
                string n="";
                if(home&&(a=="dBag"||a=="dBedside")){bool pack=a=="dBag";if(d.inBag!=pack){d.inBag=pack;Touch(d);}n=pack?"漫画进了书包。":"把漫画留在床头。";carry=true;}
                if(a=="dNextPage"||a=="dReread"){if(Read(d,home,a=="dReread"))n=a=="dReread"?"又看了一遍喜欢的那格，书签没挪。":"读完这一小段，把书签往后夹。";else n="这一段时间不够，书签还在原页。";}
                b=Say("我的漫画",carry?n+Panel(d):"摸到书包里空着的那层。昨晚漫画留在床头了。",
                    If(carry&&d.bookmark<3&&Enough(d,5),"dNextPage","接着读一段 · 5 分钟"),If(carry&&d.bookmark>0&&Enough(d,5),"dReread","重读喜欢的那格 · 5 分钟"),
                    If(home,d.inBag?"dBedside":"dBag",d.inBag?"留在床头":"装进书包"),("dClose","合上"));return true;
            }
            if((classDesk&&phase<=2||desk)&& (a=="dSketch"||a=="dStroke"||a=="dFlip")){
                if(a=="dFlip"){b=new SummerStoryBeat{flipNotebook=true,closeDialogue=true};return true;}
                string n="";if(a=="dStroke"&&Sketch(d))n="铅笔尖慢慢收住。";
                b=Say("草稿本",n+AutumnDayLife.Pages(d),If(d.sketches<3&&Enough(d,3),"dStroke",new[]{"画下蹲","接着画起跳","补上落地",""}[Mathf.Clamp(d.sketches,0,3)]+" · 3 分钟"),
                    If(d.sketches>1,"dFlip","用拇指拨一下纸角"),("dClose","夹好本子"));return true;
            }
            if((classDesk&&phase==2||desk&&phase>=2)&&a=="dWork"){b=DayWork(s);return true;}
            if((classDesk&&phase==2||desk&&phase>=2)&&a.Length==3&&(a.StartsWith("dW")||a.StartsWith("dX"))){
                int sub=a[2]-'0';if(sub>=0&&sub<3){
                    string note="";if(a[1]=='X')note=Work(s,sub)>0?"把写过的地方轻轻划了一下。":"先歇歇，刚才写过的还在。";
                    int n=NextWork(d,sub);
                    if(n==0){b=DayWork(s,note);return true;}
                    string action=sub==0?"沿着昨天的字迹接着抄":sub==1?"圈出已知条件，分行写思路":"倒回刚才那句，再跟着念";
                    int cost=(d.studySpent+n)/10-d.studySpent/10;
                    b=Say(Subjects[sub],note+action+"。写到 "+Clock(d.minute+n)+" 再决定是否继续。",
                        If(s.playerState.energy>=cost,"dX"+sub,"动笔 · "+n+" 分钟"),("dWork","换一科或收笔"),("dClose","现在合上"));return true;
                }
            }
            if(classDesk&&phase==2&&a=="dNap"){int end=Math.Min(d.minute+20,770);if(end>d.minute){
                int rest=end-d.minute;d.minute=end;s.playerState.energy=Math.Min(s.playerState.maxEnergy,s.playerState.energy+rest/5);Touch(d);}
                b=Say("课桌","手臂上压出浅浅的一道印子。没有人替我写那几页。",("dBell","下午课照常，放学到校门"),("dClose","再坐会儿"));return true;}
            if((gate||wall)&&phase==3&&a=="dHome"){d.minute=Math.Min(1290,d.minute+12);Touch(d);b=AtDayPlace(ReturnHome);return true;}
            if(gate&&phase==3&&a=="dField"){d.minute=Math.Min(1290,d.minute+6);Touch(d);b=AtDayPlace(FieldDest);return true;}
            if(wall&&phase==3&&a=="dKick"){b=new SummerStoryBeat{startWallPractice=true,closeDialogue=true};return true;}
            if(wall&&phase==3&&(a=="dSet"||a=="dSetYes")){
                int cost=PracticeCost(d,40);if(a=="dSetYes"){bool ok=Practice(s,40,false);
                    b=Say("空地",ok?"我沿着同一块砖练了一阵，把球拢回鞋边。":"今天练不动了，回家或歇一会也行。",("dClose","收球"));return true;}
                b=Say("空地","照自己熟悉的方式练到 "+Clock(d.minute+40)+"，要留出精力。不会记成亲手停稳了一球。",
                    If(d.minute+40<=1110&&s.playerState.energy>=cost,"dSetYes","照这样继续练"),("dClose","先不练"));return true;
            }
            if((bed||desk||home&&id==Family)&&phase==3&&(a=="dEvening"||a=="dGoDinner")){d.minute=Math.Max(d.minute,1140);Touch(d);b=Say("晚饭后","碗筷收好了。自己的漫画和作业本还在。");return true;}
            if(bed&&phase==3&&d.minute<1140&&(a=="dRestPage"||a=="dDoze")){
                if(a=="dDoze"){int n=Math.Min(20,1140-d.minute);d.minute+=n;s.playerState.energy=Math.Min(s.playerState.maxEnergy,s.playerState.energy+n/5);Touch(d);}
                b=Say("床边",a=="dDoze"?"醒来还是今天，刚才夹好的页还在。":"现在睡的是午觉，不会翻到明天。",If(d.minute<1140,"dDoze","眯一会儿，到 "+Clock(Math.Min(d.minute+20,1140))),("dEvening","照常吃饭，过到晚上"),("dClose","先不睡"));return true;}
            if(bed&&phase==3&&d.minute>=1140&&a=="dSleep"){b=Say("床边",Left(d)>0?"有几处功课没收尾。先睡也可以，本子不会自己写完。":"作业本已经合好，窗外也安静了。",("dSleepYes","今天就睡"),("dClose","先不睡"));return true;}
            if(bed&&phase==3&&d.minute>=1140&&a=="dSleepYes"){AutumnDayLife.Sleep(s);b=AtDayPlace(SummerHomeOpening.WakeDestination);return true;}
            if(a!=""){b=CloseDayPage();return true;}
            if(classDesk && phase==1)b=Say("课桌",AutumnDayLife.Pages(d),("dSketch","翻开草稿本"),("dBook","摸摸书包里的漫画"),("dLunch","午休再停"),("dBell","收好，照常上课到放学"));
            else if(classDesk&&phase==2)b=Say("午休","教室静了下来，桌角夹着草稿纸。",("dWork","翻开作业本"),("dSketch","接着画"),("dBook","翻翻自己的漫画"),("dNap","趴一会儿"),("dBell","照常上课，到校门"));
            else if(gate&&phase==3)b=Say("校门","从校门往里，操场墙根还有一片空地。另一条路穿过南巷回家。",("dField","去空地练球 · 6 分钟"),("dHome","走南巷回家 · 12 分钟"),("dClose","自己走走"));
            else if(wall&&phase==3)b=Say("空地",d.kicks>0?"还认得上回站过的那块砖。球挨着墙根。":"墙根一只旧球，正好能在这里试试回弹。",If(s.playerState.energy>0&&d.minute+5<=1110,"dKick","亲自试一脚"),("dSet","照自己的节奏练一阵"),("dHome","收球回家 · 12 分钟"),("dClose","先不踢"));
            else if(bed)b=Say("床边",phase==0?"书包搭在床沿，今天想在哪一段停一下？":"书页夹在老位置。并不是每一页都得今天看完。",If(phase==0,"dPlan","翻今天的手账"),("dBook","看看床头和书包"),If(phase==3,d.minute>=1140?"dSleep":"dRestPage",d.minute>=1140?"准备睡觉":"在床边歇一会儿"),("dPause","夹好这段日子，返回季节日历"));
            else if(desk)b=Say("书桌","铅笔和本子在台灯下，漫画"+(d.inBag?"在书包里。":"在床头。"),phase==0?("dPlan","翻今天的手账"):("dWork","翻开作业本"),("dBook","看看自己的漫画"),If(phase==3&&d.minute<1140,"dEvening","照常吃过晚饭"),("dClose","先不忙"));
            else if(home&&id==Family)b=Say("家里","桌上留着饭，楼里的声音慢慢静下来。",If(phase==3&&d.minute<1140,"dGoDinner","吃饭、收好碗筷"),("dClose","我先坐坐"));
            else b=CloseDayPage();
            return true;
        }
    }
}
