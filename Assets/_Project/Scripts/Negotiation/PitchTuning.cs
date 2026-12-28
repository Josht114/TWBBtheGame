using System;

namespace Oil.Negotiation
{
    /// <summary>Balance numbers for the Pitch. Edited in the Inspector on the land asset.</summary>
    [Serializable]
    public class PitchTuning
    {
        public int exchanges = 6;
        public int interestToClose = 70;
        public int suspicionToEnd = 100;

        public int plainInterest = 10;
        public int plainSuspicion = -5;
        public int promiseInterest = 20;
        public int unwantedPromiseInterest = 5;
        public int unwantedPromiseSuspicion = 5;
        public int familyInterest = 15;
        public int familyKinship = -5;
        public int flatteryInterest = 10;
        public int flatterySuspicion = 10;
        public int pressureInterest = 25;
        public int pressureSuspicion = 25;
        public int pressureTrust = -5;
        public int pressureContempt = 3;
        public int intolerableInterest = -15;
        public int intolerableSuspicion = 25;

        public int raisePercent = 10;
        public int raisePercentPerInterest = 2;

        public int lowOfferPercent = 60;
        public int lowOfferInterest = -10;
        public int lowOfferSuspicion = 15;

        public int suspicionPerFailedPitch = 10;
        public int contemptBlocksPlainTalk = 70;

        public int schoolDollars = 800;
        public int roadDollars = 500;
        public int waterDollars = 400;
        public int cropsDollars = 300;
    }
}
