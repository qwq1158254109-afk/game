using System;
using System.Collections.Generic;

namespace StudentGrowth
{
    // An optional 20-second conversation during an existing school break. It never spends a free block.
    public static partial class CampusWeekSocial
    {
        public enum ReadingRole { SecondVoice, DeskSignal }
        public const string ReadSecond = "campus_week_peer_read_second";
        public const string ReadSignal = "campus_week_peer_read_signal";
        public const string ReadTogether = "campus_week_peer_read_together";
        public const string ReadSolo = "campus_week_peer_read_solo";
        public const string ReadSignalled = "campus_week_peer_read_signalled";

        public static bool CanTryReading(GameSessionState s) =>
            At(s,3,TimePeriod.Morning) && s.HasStoryFlag(Met) && !Unrepaired(s)
            && !s.HasStoryFlag(ReadSecond) && !s.HasStoryFlag(ReadSignal);
        public static bool CanFinishReading(GameSessionState s) =>
            At(s,4,TimePeriod.Morning) && s.HasStoryFlag(Met)
            && (s.HasStoryFlag(ReadSecond) ^ s.HasStoryFlag(ReadSignal))
            && !s.HasStoryFlag(ReadTogether) && !s.HasStoryFlag(ReadSignalled) && !s.HasStoryFlag(ReadSolo);

        public static bool RehearseReading(GameSessionState s, ReadingRole role)
        {
            if (!CanTryReading(s) || (role != ReadingRole.SecondVoice && role != ReadingRole.DeskSignal)) return false;
            s.SetStoryFlag(role == ReadingRole.SecondVoice ? ReadSecond : ReadSignal);
            return true;
        }

        public static bool FinishReading(GameSessionState s, ReadingRole role)
        {
            if (!CanFinishReading(s)) return false;
            if (role == ReadingRole.SecondVoice && s.HasStoryFlag(ReadSecond)) s.SetStoryFlag(ReadTogether);
            else if (role == ReadingRole.DeskSignal && s.HasStoryFlag(ReadSignal)) s.SetStoryFlag(ReadSignalled);
            else return false;
            return true;
        }

        public static bool LetPeerReadAlone(GameSessionState s)
        {
            if(!CanFinishReading(s)) return false;
            s.SetStoryFlag(ReadSolo);
            return true;
        }

        public static string ReadingMemory(GameSessionState s)
        {
            if (s == null || !CampusWeekV2.IsActive(s)) return "";
            if (s.HasStoryFlag(ReadTogether)) return " 借书提醒是两个人念的：阿禾起头，你接了还书的地点。";
            if (s.HasStoryFlag(ReadSignalled)) return " 阿禾念完了借书提醒；你俩知道，轻敲桌沿是提醒他停一拍。";
            if (s.HasStoryFlag(ReadSolo)) return " 你把台前的位置留给阿禾。借书提醒是他自己念完的。";
            if (!s.HasStoryFlag(ReadSecond) && !s.HasStoryFlag(ReadSignal)) return "";
            if (CampusWeekV2.Day(s)>4 || (CampusWeekV2.Day(s)==4 && CampusWeekV2.Moment(s)!=TimePeriod.Morning))
                return " 你们排练过借书提醒，那天没一起念。";
            return s.HasStoryFlag(ReadSecond) ? " 周四早课间，阿禾念头一句，你接后半句；没赶上他会自己念。"
                : " 周四早课间，阿禾念借书提醒，你轻敲桌沿帮他停一拍；没赶上他会自己念。";
        }

        static void OpenReading(GameSessionState s)
        {
            if (CanTryReading(s))
            {
                void Choose(ReadingRole role) {
                    if (!RehearseReading(s,role)) return;
                    string id=role==ReadingRole.SecondVoice ? "read_split" : "read_tap";
                    ShowReceipt(ReadScene(id).title,ReadScene(id).body);
                }
                OpenScene("read_offer", new Pick("你念前一句，我接后一句",()=>Choose(ReadingRole.SecondVoice)),
                    new Pick("你来念，我敲桌子提醒你停一停",()=>Choose(ReadingRole.DeskSignal)),
                    new Pick("这次先不了",null));
                return;
            }
            if (!CanFinishReading(s)) return;
            bool second=s.HasStoryFlag(ReadSecond);
            void Finish() {
                if (!FinishReading(s,second?ReadingRole.SecondVoice:ReadingRole.DeskSignal)) return;
                var result=ReadScene(second?"read_split_done":"read_tap_done");
                ShowReceipt(result.title,result.body);
            }
            OpenScene(second?"read_split_go":"read_tap_go",new Pick(second?"接上：放回窗边的蓝筐。":"用指尖轻敲一下桌沿",Finish),
                new Pick("让阿禾自己来",()=>{
                    if(!LetPeerReadAlone(s))return;
                    var solo=ReadScene("read_solo"); ShowReceipt(solo.title,solo.body);
                }));
        }

        // The same optional button is reachable from the normal school schedule without another trip.
        // Keep the previous first choice: ignoring the side story never interrupts the main route.
        static Pick ReadingButton(GameSessionState s, string markSeen = null)
        {
            if (!CanTryReading(s) && !CanFinishReading(s)) return null;
            return new Pick(CanTryReading(s)?"看看阿禾手里的小纸条":"听阿禾念借书提醒",()=>{
                if (!CanTryReading(s) && !CanFinishReading(s)) return;
                if (markSeen!=null) s.SetStoryFlag(markSeen);
                OpenReading(s);
            });
        }

        static void OpenBreakWithReading(string sceneId,GameSessionState s,string markSeen,int day,string extra=null)
        {
            var period=CampusWeekV2.Moment(s);
            var picks=new List<Pick>{new Pick("回到座位",()=>{if(At(s,day,period))s.SetStoryFlag(markSeen);})};
            var read=ReadingButton(s,markSeen);
            if(read!=null) picks.Add(read);
            if(string.IsNullOrEmpty(extra))OpenScene(sceneId,picks.ToArray());
            else Present("昨天的还书条",extra,"阿禾",null,picks.ToArray());
        }
    }
}
