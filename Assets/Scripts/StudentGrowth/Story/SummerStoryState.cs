using System;
using System.Collections.Generic;

namespace StudentGrowth
{
    /// <summary>Only claims the child can carry forward. Day counts playable dates, not elapsed calendar days.</summary>
    [Serializable]
    public sealed partial class SummerStoryState
    {
        public int day = 1;
        // Zero is a pre-exploration save. Only the calendar can advance the story date.
        public int minuteOfDay, clockDay, restedDay, mealDay, capLossToday, capLossTomorrow;
        // Zero for old saves / paid-in-full meals. Positive only during a live, interrupted picnic.
        public int mealEndMinute;
        public float roamSeconds;
        public List<string> explorationUses = new List<string>();
        public int readingDay, flightReturnDay, outsideDay, reportedDay, lateReturns;
        public bool readOn, wentByBell, stayedToRead, returnedByHand, calledLine, usedLine;
        public bool heardTrees, declinedWatch, movedGoalSeen, lateHome, shelteredLate, keptPromise;
        public bool collectedButton, noticedButton, receivedTruckPrint, ballRetrieved;
        public bool streetBallSelfCollected, streetBallShelterSpoke;
        public bool madeBookmark, streetSeen, buttonReturned, heardNightEcho;
        // Once per situation per day; survives going indoors and reloading.
        public int weatherThoughtDay, wallThoughtDay, eveningThoughtDay;
        public int recallDay;
        public bool inStreet, triedFold;
        public string dusk = "", rain = "", pendingId = "", pendingChallenge = "";
        public bool outdoor;
        public string outdoorEntry = "";
        public bool wentOut, spokeNeighbor, pinnedPage, wroteWish, gaveBackPlane, buriedPlane;
        // New memories default to unknown in older saves. Hearing, holding, promising and arriving are independent.
        public bool planeLeftAtHome, windowTalked, windowInvited, windowStayed, essayHeardDownstairs, sawNeighborAtDoor;
        public int windowWaitUntil;
        public bool visitedMorningShed, fatherWarnedInPerson, declinedNewRide, carriedPicnicCloth, clothAtHome, keptClothString, stringLeftBehind;
        public bool hostKnowsChild, volunteeredGate, knewReunionDate, wroteEssayDraft, handedSelfShotPrint, knewClosedField;
        public bool fixedWheelTogether, watchedWheelRepair, heardWheelRepair, girlShotAlone;
        public int repairByDadDay, sketchGivenDay, sketchFollowedDay;
        public bool sketchReversed, sketchCorrected, heardSketchResult, neighborReachedGate;
        public bool shopMadeRoom, girlMadeRoom, ruledBallOut, explainedMissedWait;
        public bool momHeld, stripTried, stripSolved, stripCircled;
        public bool earlyRide, warnedEarly, waitedForDad, ridePromise, wheelFixed, wheelGame;
        public bool heardDetour, metGirl, toldGirl, waitOffer, waitPromise, waitedTogether;
        public bool gotShot, sawPrint, oldPhotoSeen, observedRoof, viewpointSeen, gotAngle;
        // Old photograph, ice-cream truck print and the later group portrait never share ownership.
        public int borrowedDay, guideDay, retakeDay;
        public bool foundTogether, retakeSeen, truckPrintReady, cameraPromised;
        public bool sketchedRidge, sketchedEave, sketchUsed, negativeAligned, printOverlay;
        public bool relayedChange, waitedInVain, checkedAtHome, dadSentWord;
        public bool dadAtShed, wheelSpun, wheelAtTop;
        public int repairDay, ridePlanDay;
        public bool rideLearned, rodeStreet, cycledWithCloth;
        public int iceDay;
        public int sodaDay, hawDay;
        public bool metBoy, stoppedBall, kicked, disputed, settledLine, fieldOffer, fieldTested, drewLine;
        public bool lotSeen, shelterSeen, metComic, hadMap, comicWantsRoute;
        public string mapKind = "", meetPlan = "";
        public int meetDay;
        public bool paperGiven, clapAnswered, meetDone, comicWent, comicWaited, lateTalk;
        public bool invited, joinedPlan, sentWord, bringCloth, delivered, prepared, bagged, covered;
        public bool teamReady, leftEarly, wetLunch, wetComic, sawLatch, spokeUp, sawClassPicture;
        public bool attendedMeal, movedParcel, movedBook;
        public bool indoorMeal, indoorPose, shadowRabbit, listeningToRain, indoorsOffered;
        public bool stormHostAgreed, stormRoomVisited;
        public bool sandwichesMade, athleteAtMeal, cameraAtMeal, dismissedLunch, showedStar;
        public bool photoTaken, photoDeveloped, inPhoto, photoGiven, photoReturned, heardApology;
        public int photoPeople;
        public bool carrierAccepted, pendingPlane, deliveredPlane, heardPlane, stoneByDrawing;
        public bool foundEraser, airportBox;
        public bool carriedLine, uphillTried, goalTurned;
        public string letter = "", letterWhere = "", answer = "", essay = "";
        public bool invitedToHill, notedDate, visitedGate, witnessedBurial, knowsStone, learnedDelivery;
        public bool airport, movedAirport, landedAfterMove, airportNextDay;
        public int target, airportDay, wing, pilot;
        public List<Flight> flights = new List<Flight>();

        [Serializable]
        public sealed class Flight
        {
            // Fixed take-off seam; units are floor tiles. Two slips can mark just one numbered flight.
            public int number, day, plane, wing, wind, landing;
            public bool floor, paper, pairedMarks;
        }

        // Never commit a callback from a stale menu or serialize cursor state as narrative evidence.
        [NonSerialized] internal string openId;
        [NonSerialized] internal string[] available;
    }

    public sealed class SummerStoryBeat
    {
        public string speaker = "", text = "", challengeId = "", destination = "";
        public string[] options = Array.Empty<string>(), choices = Array.Empty<string>();
        public bool refreshWorld, spinWheel, closeDialogue, showNeighborKitchen;
        internal bool openRelayBattle, startWeekAuto, startWallPractice, flipNotebook;
        internal StreetBallResponse streetBallResponse;
    }
}
