using RimWorld;
using System.Linq;
using Verse;

namespace SpeakUp
{
    using static DialogManager;
    public class Talk
    {
        public static int count => SpeakUpSettings.linesPerConversation;
        public static int interval => SpeakUpSettings.ticksBetweenLines;

        public int
            latestReplyCount = 0,
            expireTick = 0;
        public int remainingReplies => SpeakUpSettings.linesPerConversation - latestReplyCount;

        public Pawn nextInitiator, nextRecipient;

        private string tagToContinue = "continue";

        public Talk(string tag)
        {
            nextInitiator = Initiator;
            nextRecipient = Recipient;
            Reply(tag);
        }

        public void MakeReply(InteractionDef intDef, bool swap = true)
        {
            var time = Current.gameInt.tickManager.ticksGameInt + interval;
            if (swap) SwapRoles();
            expireTick = time + 1;
            latestReplyCount += 1;
            if (Scheduled.Any(x => x.Emitter == nextInitiator && x.IntDef == intDef && x.Iteration == latestReplyCount))
            {
                var talks = Scheduled.Select(x => x.Talk).Distinct().Where(y => y.nextInitiator == nextInitiator || y.nextRecipient == nextInitiator).Count();
                Log.Error($"[SpeakUp] {nextInitiator} tried to repeat a reply for {intDef} while talking to {nextRecipient}.\n" +
                    $"{nextInitiator} is participating in {talks} current talks");
                return;
            }
            Scheduled.Add(new Statement(nextInitiator, nextRecipient, time, intDef, this, latestReplyCount));
            ScheduledCount = Scheduled.Count;
        }

        public void Reply(string tag)
        {
            
            if (SpeakUpSettings.sameRegionRestriction)
            {
                // Old log entries are re-resolved whenever the Social tab is drawn, so either pawn
                // may since have left the map (caravan, death, world pawn). Bail out instead of
                // querying a region grid with a position that does not belong to it.
                Pawn initiator = Initiator, recipient = Recipient;
                if (initiator == null || recipient == null || !initiator.Spawned || !recipient.Spawned) return;
                Map map = initiator.Map;
                if (map == null || recipient.Map != map) return;
                if (RegionAndRoomQuery.DistirctAtFast(initiator.Position, map, RegionType.Normal) != RegionAndRoomQuery.DistirctAtFast(recipient.Position, map, RegionType.Normal) &&
                    initiator.Position.DistanceTo(recipient.Position) >= 14f) return;
            }
             
            if (remainingReplies > 0)
            {
                bool continuing = tag == tagToContinue;
                InteractionDef intDef = continuing ? lastInteractionDef : DefDatabase<InteractionDef>.GetNamed(tag, false);
                if (intDef != null) MakeReply(intDef, !continuing);
                else Log.Warning($"[SpeakUp] {nextInitiator} talked about {tag}, but there isn't an appropriate interactionDef to respond.");
            }
        }

        private void SwapRoles()
        {
            Pawn swapped = nextInitiator;
            nextInitiator = nextRecipient;
            nextRecipient = swapped;
        }
    }
}
