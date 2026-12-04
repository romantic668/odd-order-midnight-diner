namespace OddOrder
{
    public enum TapVerdict
    {
        /// <summary>Correct next step.</summary>
        Advance,
        /// <summary>Optional garnish accepted.</summary>
        Garnish,
        NoActiveOrder,
        WrongStep,
        DishAlreadyComplete,
        GarnishNotOffered,
        GarnishTooEarly,
        GarnishAlreadyAdded,
        StationBlocked,
        KitchenBusy
    }

    public readonly struct TapResult
    {
        public readonly TapVerdict Verdict;
        /// <summary>Plain-language explanation for the player.</summary>
        public readonly string Message;
        /// <summary>Only wrong recipe steps cost accuracy. Everything else is just explained.</summary>
        public readonly bool IsMistake;

        public TapResult(TapVerdict verdict, string message, bool isMistake = false)
        {
            Verdict = verdict;
            Message = message;
            IsMistake = isMistake;
        }

        public bool Accepted => Verdict == TapVerdict.Advance || Verdict == TapVerdict.Garnish;
    }

    /// <summary>State of the kitchen that matters when judging a tap.</summary>
    public struct TapContext
    {
        public bool kitchenBusy;
        public string busyStationName;
        public bool stationBlocked;
        public string blockerName;
        public bool garnishOffered;
    }

    /// <summary>
    /// The complete rulebook for tapping a station. Pure logic with a message for every
    /// outcome, so the player is never penalised by a rule they were not told about.
    /// </summary>
    public static class RecipeRules
    {
        public static TapResult Evaluate(Order active, StationDefinition station, TapContext context)
        {
            if (station == null)
                return new TapResult(TapVerdict.NoActiveOrder, "That station is not set up.");

            if (context.kitchenBusy)
                return new TapResult(TapVerdict.KitchenBusy,
                    $"Still busy at the {Fallback(context.busyStationName, "station")} - one moment!");

            if (context.stationBlocked)
                return new TapResult(TapVerdict.StationBlocked,
                    $"{Fallback(context.blockerName, "Something")} is blocking {station.displayName}. Orders that need it are not losing patience.");

            if (active == null || !active.IsOpen)
                return new TapResult(TapVerdict.NoActiveOrder, "Pick an order first: tap a customer's order bubble.");

            string dish = active.Dish.displayName;

            if (station.kind == StationKind.Garnish)
            {
                if (!context.garnishOffered)
                    return new TapResult(TapVerdict.GarnishNotOffered,
                        "Garnish is only for photo requests (look for the camera on the order).");
                if (!active.PrepComplete)
                    return new TapResult(TapVerdict.GarnishTooEarly,
                        $"Garnish goes on last. Next for {dish}: {active.NextStation.stepInstruction}.");
                if (active.Garnished)
                    return new TapResult(TapVerdict.GarnishAlreadyAdded, "Already garnished - it looks great. Serve it!");
                return new TapResult(TapVerdict.Garnish, "Garnished! Photo bonus added to the tip.");
            }

            if (active.PrepComplete)
            {
                string who = active.Customer != null ? active.Customer.Definition.displayName : "the customer";
                return new TapResult(TapVerdict.DishAlreadyComplete,
                    $"{dish} is finished. Tap {who} to serve it.");
            }

            var expected = active.NextStation;
            if (station == expected)
                return new TapResult(TapVerdict.Advance, string.Empty);

            return new TapResult(TapVerdict.WrongStep,
                $"{dish} needs \"{expected.stepInstruction}\" next, not {station.displayName}. That mistake trims the tip.",
                isMistake: true);
        }

        private static string Fallback(string value, string fallback) => string.IsNullOrEmpty(value) ? fallback : value;
    }
}
