using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace OddOrder.EditorTools
{
    /// <summary>
    /// Writes the default content (stations, dishes, customers, events, shifts) as
    /// ScriptableObject assets in Assets/OddOrder/Data. Everything here is plain data: after
    /// generating, edit the assets in the Inspector or add new ones - no code changes needed.
    /// Re-running the generator resets the default assets to these values and keeps any
    /// extra assets you created yourself.
    /// </summary>
    public static class ContentGenerator
    {
        public static GameDatabase Generate(ArtLibrary art)
        {
            ArtAssets.EnsureFolder(ArtAssets.DataFolder);

            // ------------------------------------------------------------ stations
            var broth = Station("broth", "Star Broth", "Ladle in Star Broth", StationKind.Ingredient, 0f, Palette.Teal, StationSound.Pour, PropFactory.Broth);
            var noodles = Station("noodles", "Noodles", "Add Noodles", StationKind.Ingredient, 0f, Palette.Amber, StationSound.Pop, PropFactory.Noodles);
            var potato = Station("potato", "Potatoes", "Grab Potatoes", StationKind.Ingredient, 0f, Palette.Hex("C98A4B"), StationSound.Pop, PropFactory.Potato);
            var patty = Station("patty", "Patty", "Grab a Patty", StationKind.Ingredient, 0f, Palette.Coral, StationSound.Pop, PropFactory.Patty);
            var bun = Station("bun", "Bun", "Add a Bun", StationKind.Ingredient, 0f, Palette.Hex("E9A552"), StationSound.Pop, PropFactory.Bun);
            var cheese = Station("cheese", "Moon Cheese", "Add Moon Cheese", StationKind.Ingredient, 0f, Palette.Butter, StationSound.Sparkle, PropFactory.Cheese);
            var stove = Station("stove", "Stove", "Simmer on the Stove", StationKind.Cooker, 1.5f, Palette.Coral, StationSound.Bubble, PropFactory.Stove);
            var fryer = Station("fryer", "Fryer", "Crisp in the Fryer", StationKind.Cooker, 1.6f, Palette.Amber, StationSound.Fry, PropFactory.Fryer);
            var grill = Station("grill", "Grill", "Sear on the Grill", StationKind.Cooker, 1.6f, Palette.CoralDeep, StationSound.Sizzle, PropFactory.Grill);
            var garnish = Station("garnish", "Garnish", "Add a Garnish", StationKind.Garnish, 0f, Palette.Leaf, StationSound.Sparkle, PropFactory.Garnish);

            // -------------------------------------------------------------- dishes
            var soup = Dish("zero_gravity_soup", "Zero-Gravity Soup", "Star broth that floats a little. Do not sneeze near it.",
                36f, 8, 100, Palette.Teal, PropFactory.DishSoup, broth, cheese, stove);
            var fries = Dish("bandit_fries", "Bandit Fries", "Crispy fries under a blanket of moon cheese. Guard them.",
                36f, 8, 100, Palette.Amber, PropFactory.DishFries, potato, fryer, cheese);
            var burger = Dish("comet_burger", "Comet Burger", "A seared patty with a moon cheese tail.",
                42f, 11, 130, Palette.Coral, PropFactory.DishBurger, patty, grill, bun, cheese);
            var phantomNoodles = Dish("inside_out_noodles", "Inside-Out Noodles", "Phantom style: crispy on the outside, broth poured on last.",
                44f, 12, 140, Palette.Hex("B79CFF"), PropFactory.DishNoodles, noodles, stove, fryer, broth);

            // ----------------------------------------------------------- customers
            var zorp = Customer("zorp", "Zorp", "Alien tourist", "Patient and generous. Loves Zero-Gravity Soup.", c =>
            {
                c.patienceMultiplier = 1.3f;
                c.tipMultiplier = 1.25f;
                c.favoriteDish = soup;
                c.favoriteWeight = 3f;
                c.look = CustomerLook.Alien;
                c.reaction = ReactionStyle.Levitate;
                c.primaryColor = Palette.Hex("7EDC8F");
                c.secondaryColor = Palette.Hex("B79CFF");
                c.accentColor = Palette.Coral;
                c.voicePitch = 1.45f;
                c.greetLines = new[] { "Greetings, food human!", "Take me to your ladle.", "One Earth snack, please." };
                c.waitingLines = new[] { "My saucer is double parked.", "Is waiting a human hobby?" };
                c.perfectLines = new[] { "Five moons out of five!", "My antenna is tingling!", "I will tell my planet!" };
                c.happyLines = new[] { "Acceptable Earth cuisine.", "Zorp is pleased." };
                c.mehLines = new[] { "On my planet this is a hat.", "Interesting... texture." };
                c.leaveLines = new[] { "Beaming up hungry.", "Zorp will try Mars instead." };
            });

            var rascal = Customer("rascal", "Rascal", "Fry bandit", "In a hurry: less patience than most. Loves Bandit Fries.", c =>
            {
                c.patienceMultiplier = 0.8f;
                c.tipMultiplier = 1f;
                c.favoriteDish = fries;
                c.favoriteWeight = 4f;
                c.look = CustomerLook.Raccoon;
                c.reaction = ReactionStyle.Scamper;
                c.primaryColor = Palette.Hex("8E90A6");
                c.secondaryColor = Palette.Hex("DCD8E4");
                c.accentColor = Palette.Amber;
                c.voicePitch = 1.25f;
                c.greetLines = new[] { "I'm paying this time. Probably.", "Psst. Fries. Now.", "Nobody saw me come in." };
                c.waitingLines = new[] { "Those bins won't raid themselves.", "Tick tock, chef." };
                c.perfectLines = new[] { "Hot fries! Hot fries!", "Worth every stolen coin!", "You're the real bandit." };
                c.happyLines = new[] { "Not bad, chef.", "Snack secured." };
                c.mehLines = new[] { "I've had better from bins.", "Eh. Still food." };
                c.leaveLines = new[] { "Fine, I'll check the bins.", "Too slow! I'm off." };
            });

            var quill = Customer("lady_quill", "Lady Quill", "Food critic", "Zero mistakes doubles her tip. Any mistake halves it.", c =>
            {
                c.patienceMultiplier = 1f;
                c.tipMultiplier = 1f;
                c.perfectTipMultiplier = 2f;
                c.mistakeTipMultiplier = 0.5f;
                c.look = CustomerLook.Critic;
                c.reaction = ReactionStyle.Nod;
                c.primaryColor = Palette.Hex("4A3F78");
                c.secondaryColor = Palette.Hex("C9C2D6");
                c.accentColor = Palette.Coral;
                c.voicePitch = 0.8f;
                c.greetLines = new[] { "I shall be taking notes.", "Impress me, chef.", "My pencil is sharpened." };
                c.waitingLines = new[] { "Noting the wait...", "Hmm. Hmm hmm." };
                c.perfectLines = new[] { "Flawless. Write that down.", "Exquisite!", "A rare perfect score." };
                c.happyLines = new[] { "Quite respectable.", "A solid effort." };
                c.mehLines = new[] { "I noticed that slip.", "Bold. Not good, but bold." };
                c.leaveLines = new[] { "One star for the lamp.", "My review will be brief." };
            });

            var pixel = Customer("pixel", "Pixel", "Food influencer", "Optional: add Garnish to the finished plate for +50% tip.", c =>
            {
                c.patienceMultiplier = 0.95f;
                c.tipMultiplier = 1f;
                c.wantsPhotoPlate = true;
                c.photoTipBonus = 0.5f;
                c.look = CustomerLook.Influencer;
                c.reaction = ReactionStyle.Pose;
                c.primaryColor = Palette.Coral;
                c.secondaryColor = Palette.Hex("7C5CFF");
                c.accentColor = Palette.Teal;
                c.voicePitch = 1.15f;
                c.greetLines = new[] { "Make it photogenic!", "Hi chat, we're at a diner!", "Lighting here is a vibe." };
                c.waitingLines = new[] { "Chat is getting hungry.", "Posting a countdown..." };
                c.perfectLines = new[] { "This is SO going viral!", "Obsessed. Posting now!", "Ten out of ten plate." };
                c.happyLines = new[] { "Cute! Chat approves.", "Solid snack content." };
                c.mehLines = new[] { "I'll... add a filter.", "We'll call it rustic." };
                c.leaveLines = new[] { "Unfollowing this diner.", "Chat, we're leaving." };
            });

            var wisp = Customer("wisp", "Wisp", "Friendly ghost", "Has all eternity: very patient. Loves Inside-Out Noodles.", c =>
            {
                c.patienceMultiplier = 1.6f;
                c.tipMultiplier = 0.9f;
                c.favoriteDish = phantomNoodles;
                c.favoriteWeight = 3.5f;
                c.look = CustomerLook.Ghost;
                c.reaction = ReactionStyle.Wobble;
                c.primaryColor = Palette.Hex("EAF6FF");
                c.secondaryColor = Palette.Hex("B7D4F2");
                c.accentColor = Palette.Teal;
                c.voicePitch = 0.95f;
                c.greetLines = new[] { "Boo! Sorry. Habit.", "Table for one... ish.", "I've been dying to eat here." };
                c.waitingLines = new[] { "No rush. I have forever.", "Oooooo... take your time." };
                c.perfectLines = new[] { "Spook-tacular!", "I could haunt this place!", "Boo-tiful plate." };
                c.happyLines = new[] { "Lovely. It goes right through me.", "Warm and cosy." };
                c.mehLines = new[] { "A bit lifeless. Like me.", "I've tasted scarier." };
                c.leaveLines = new[] { "I'll just fade away then.", "Even ghosts get hungry." };
            });

            // -------------------------------------------------------------- events
            var outage = Event<PowerOutageEvent>("power_outage", "Power outage!", "POWER", 12f, Palette.Amber,
                "The lights dimmed. Station name tags stay lit, and guests lose patience at half speed until the power returns.", e =>
                {
                    e.lightLevel = 0.22f;
                    e.patienceDrain = 0.5f;
                });
            var raid = Event<RaccoonRaidEvent>("raccoon_raid", "Raccoon raid!", "RACCOON", 10f, Palette.Hex("8E90A6"),
                "A raccoon is sitting on {station}. Tap it {taps} times to shoo it, or wait it out. Orders that need {station} do not lose patience meanwhile.", e =>
                {
                    e.tapsToShoo = 3;
                    e.critterName = "A raccoon";
                    e.furColor = Palette.Hex("8E90A6");
                });
            var critic = Event<CriticVisitEvent>("critic_visit", "Surprise critic!", "CRITIC", 30f, Palette.TealDeep,
                "A rival critic is watching from the corner. Every order served with zero mistakes earns +{bonus}% tip. Nothing is lost otherwise.", e =>
                {
                    e.accurateTipBonus = 0.5f;
                    e.criticCharacter = quill;
                });
            var photo = Event<PhotoRequestEvent>("photo_request", "Photo request!", "PHOTO", 30f, Palette.Hex("7C5CFF"),
                "Plates are going online! Optional: tap Garnish on any finished plate for +{bonus}% tip. Skipping it costs nothing.", e =>
                {
                    e.garnishTipBonus = 0.4f;
                });
            var mixup = Event<DeliveryMixupEvent>("delivery_mixup", "Delivery mix-up!", "MIX-UP", 10f, Palette.Coral,
                "Two tickets were swapped. {a} now wants {dishA}, and {b} now wants {dishB}. Prep already done stays with its ticket.", _ => { });
            var surpriseRush = Event<RushHourEvent>("surprise_rush", "Surprise rush!", "RUSH", 20f, Palette.Coral,
                "A tour bus just parked! Guests arrive faster for a while, but they wait {patience}% longer and every order tips +{bonus}%.", e =>
                {
                    e.arrivalSpeed = 1.9f;
                    e.patienceFactor = 1.25f;
                    e.tipBonus = 0.25f;
                    e.minGuestsLeft = 3;
                });

            // -------------------------------------------------------------- shifts
            var quiet = Shift("shift_1_quiet_night", "Quiet Night", "Easy does it",
                "A calm shift to learn the kitchen. The next station to tap glows.", Palette.Teal, s =>
                {
                    s.customerCount = 8;
                    s.maxAtCounter = 2;
                    s.firstArrivalDelay = 2f;
                    s.arrivalGap = new Vector2(3.5f, 6f);
                    s.patienceMultiplier = 1.4f;
                    s.endPatienceFactor = 0.95f;
                    s.endArrivalGapFactor = 0.9f;
                    s.showStationHints = true;
                    s.dishes = new List<DishDefinition> { soup, fries };
                    s.customers = new List<CustomerDefinition> { zorp, wisp, rascal, quill };
                    s.events = new List<DinerEventDefinition> { raid, critic };
                    s.maxEvents = 1;
                    s.firstEventDelay = 30f;
                    s.eventGap = 20f;
                    s.startingReputation = 50;
                    s.oneStarReputation = 40;
                    s.twoStarReputation = 65;
                    s.threeStarReputation = 85;
                });

            var rush = Shift("shift_2_midnight_rush", "Midnight Rush", "Three at the counter",
                "A busier counter and the Comet Burger joins the menu. Hints still glow.", Palette.Amber, s =>
                {
                    s.productId = ProductIds.MidnightRush;
                    s.customerCount = 11;
                    s.maxAtCounter = 3;
                    s.firstArrivalDelay = 2f;
                    s.arrivalGap = new Vector2(2.5f, 5f);
                    s.patienceMultiplier = 1.15f;
                    s.endPatienceFactor = 0.9f;
                    s.endArrivalGapFactor = 0.85f;
                    s.showStationHints = true;
                    s.dishes = new List<DishDefinition> { soup, fries, burger };
                    s.customers = new List<CustomerDefinition> { zorp, wisp, rascal, quill, pixel };
                    s.events = new List<DinerEventDefinition> { outage, raid, critic, photo, mixup, surpriseRush };
                    s.maxEvents = 2;
                    s.firstEventDelay = 25f;
                    s.eventGap = 22f;
                    s.startingReputation = 45;
                    s.oneStarReputation = 40;
                    s.twoStarReputation = 65;
                    s.threeStarReputation = 85;
                });

            var frenzy = Shift("shift_3_full_moon", "Full Moon Frenzy", "No hints, full menu",
                "Every dish, every guest and up to three surprises. Read the ticket - nothing glows.", Palette.Coral, s =>
                {
                    s.productId = ProductIds.FullMoonFrenzy;
                    s.customerCount = 14;
                    s.maxAtCounter = 3;
                    s.firstArrivalDelay = 2f;
                    s.arrivalGap = new Vector2(2f, 4f);
                    s.patienceMultiplier = 1f;
                    s.endPatienceFactor = 0.85f;
                    s.endArrivalGapFactor = 0.8f;
                    s.showStationHints = false;
                    s.dishes = new List<DishDefinition> { soup, fries, burger, phantomNoodles };
                    s.customers = new List<CustomerDefinition> { zorp, wisp, rascal, quill, pixel };
                    s.events = new List<DinerEventDefinition> { outage, raid, critic, photo, mixup, surpriseRush };
                    s.maxEvents = 3;
                    s.firstEventDelay = 22f;
                    s.eventGap = 20f;
                    s.startingReputation = 35;
                    s.oneStarReputation = 45;
                    s.twoStarReputation = 70;
                    s.threeStarReputation = 90;
                });

            // ------------------------------------------------------------ database
            var db = ArtAssets.LoadOrCreate<GameDatabase>(ArtAssets.DatabasePath);
            db.stations = new[] { broth, noodles, potato, patty, bun, cheese, stove, fryer, grill, garnish };
            db.dishes = new[] { soup, fries, burger, phantomNoodles };
            db.customers = new[] { zorp, rascal, quill, pixel, wisp };
            db.events = new DinerEventDefinition[] { outage, raid, critic, photo, mixup, surpriseRush };
            db.shifts = new[] { quiet, rush, frenzy };
            db.scoring = new ScoreTuning();
            db.art = art;
            if (db.audio == null) db.audio = new AudioLibrary();
            EditorUtility.SetDirty(db);

            AssetDatabase.SaveAssets();
            return db;
        }

        private static StationDefinition Station(string id, string name, string instruction, StationKind kind, float seconds, Color accent,
            StationSound sound, string propKey)
        {
            var s = ArtAssets.LoadOrCreate<StationDefinition>($"{ArtAssets.DataFolder}/Stations/Station_{id}.asset");
            s.id = id;
            s.displayName = name;
            s.stepInstruction = instruction;
            s.kind = kind;
            s.workSeconds = seconds;
            s.accent = accent;
            s.sound = sound;
            s.propKey = propKey;
            EditorUtility.SetDirty(s);
            return s;
        }

        private static DishDefinition Dish(string id, string name, string blurb, float patience, int tip, int points, Color accent, string propKey,
            params StationDefinition[] steps)
        {
            var d = ArtAssets.LoadOrCreate<DishDefinition>($"{ArtAssets.DataFolder}/Dishes/Dish_{id}.asset");
            d.id = id;
            d.displayName = name;
            d.blurb = blurb;
            d.steps = new List<StationDefinition>(steps);
            d.patienceSeconds = patience;
            d.baseTip = tip;
            d.basePoints = points;
            d.accent = accent;
            d.propKey = propKey;
            EditorUtility.SetDirty(d);
            return d;
        }

        private static CustomerDefinition Customer(string id, string name, string title, string trait, System.Action<CustomerDefinition> fill)
        {
            var c = ArtAssets.LoadOrCreate<CustomerDefinition>($"{ArtAssets.DataFolder}/Customers/Customer_{id}.asset");
            c.id = id;
            c.displayName = name;
            c.title = title;
            c.traitNote = trait;
            // Reset the optional rules so re-running the generator gives the documented defaults.
            c.patienceMultiplier = 1f;
            c.tipMultiplier = 1f;
            c.perfectTipMultiplier = 1f;
            c.mistakeTipMultiplier = 1f;
            c.wantsPhotoPlate = false;
            c.favoriteDish = null;
            fill(c);
            EditorUtility.SetDirty(c);
            return c;
        }

        private static T Event<T>(string id, string title, string badge, float duration, Color accent, string banner, System.Action<T> fill)
            where T : DinerEventDefinition
        {
            var e = ArtAssets.LoadOrCreate<T>($"{ArtAssets.DataFolder}/Events/Event_{id}.asset");
            e.id = id;
            e.title = title;
            e.badge = badge;
            e.duration = duration;
            e.accent = accent;
            e.bannerText = banner;
            fill(e);
            EditorUtility.SetDirty(e);
            return e;
        }

        private static ShiftDefinition Shift(string id, string name, string tagline, string description, Color accent, System.Action<ShiftDefinition> fill)
        {
            var s = ArtAssets.LoadOrCreate<ShiftDefinition>($"{ArtAssets.DataFolder}/Shifts/Shift_{id}.asset");
            s.id = id;
            s.displayName = name;
            s.tagline = tagline;
            s.description = description;
            s.accent = accent;
            s.productId = string.Empty; // free unless the fill callback names a store product
            fill(s);
            EditorUtility.SetDirty(s);
            return s;
        }
    }
}
