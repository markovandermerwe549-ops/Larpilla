using System;
using System.Collections.Generic;

namespace Larpilla.Economy
{
    public enum CheerKind : byte { Money, Level, Achievement, QuestDone, Title, Costume }
    /// <summary>Good news to show the player.</summary>
    public struct Cheer { public CheerKind Kind; public string Text, Note; public int Bux, Xp; }
    /// <summary>How a timed run went. Before is the old best time, 0 if there was none.</summary>
    public struct RunResult { public bool First, Record, NewMedal; public int Before, Bux, Xp; }
    public struct CatchNews { public bool First, Record; public int Xp; }

    /// <summary>
    /// One player's career: counts what they do, and turns it into experience, levels, achievements and quests. Every
    /// reward goes through the bank under a name of its own, so nothing is ever paid twice, whatever happens in between.
    /// </summary>
    public sealed class Career
    {
        public readonly GameSave Save; public readonly Bank Bank; readonly Func<long> now; readonly HashSet<int> done;
        public readonly Queue<Cheer> Cheers = new Queue<Cheer>();
        /// <summary>Something worth saving and redrawing changed.</summary>
        public event Action Changed;
        /// <summary>Grows with every change.</summary>
        public int Version { get; private set; }
        public Quest[] Daily { get; private set; } public Quest[] Weekly { get; private set; }

        public Career(GameSave save, Func<long> unixNow) { Save = save; now = unixNow; save.Mend(); foreach (var f in save.loose) Keep(f, int.MaxValue); save.loose = Array.Empty<CoolFish>(); Bank = new Bank(save.money, unixNow); done = new HashSet<int>(save.done); Bank.Moved += OnMoved; Roll(); }

        public int Level => Levels.Of(Save.xp); public string Title => Levels.Title(Level); public long this[Stat s] => Save.stats[(int)s];
        void Touch() { Version++; Changed?.Invoke(); }

        void OnMoved(int amount, Why why, string what) { if (amount > 0) Save.stats[(int)Stat.BuxEarned] += amount; else if (why == Why.Shop) Save.stats[(int)Stat.BuxSpent] -= amount; Check(amount > 0 ? Stat.BuxEarned : Stat.BuxSpent); Touch(); }

        /// <summary>Something happened, this many times.</summary>
        public void Count(Stat s, long by = 1) { if (by <= 0) return; Save.stats[(int)s] += by; Check(s); Touch(); }
        /// <summary>A record: only ever goes up.</summary>
        public void Reach(Stat s, long value) { if (value <= Save.stats[(int)s]) return; Save.stats[(int)s] = value; Check(s); Touch(); }

        public void Learn(int xp)
        {
            if (xp <= 0) return; Save.xp = Math.Min(Save.xp + xp, Levels.At(Levels.Most)); int l = Level;
            while (Save.levelPaid < l) { int n = ++Save.levelPaid, bux = Bank.Pay(Levels.Reward(n), Why.Level, "LEVEL " + n, "level:" + n); Cheers.Enqueue(new Cheer { Kind = CheerKind.Level, Text = "LEVEL " + n, Note = Levels.NewTitle(n) is string t ? "NEW TITLE: " + t : "", Bux = bux }); }
            Touch();
        }

        // ---- achievements ------------------------------------------------------------------------------------------

        public bool Has(int achievement) => done.Contains(achievement); public int Reached => done.Count;
        public long Progress(Achievement a) => a.Fish != 0 ? CountOf(a.Fish) : Save.stats[(int)a.Stat];
        void Check(Stat s) { long v = Save.stats[(int)s]; foreach (var a in Achievements.All) if (a.Fish == 0 && a.Stat == s && v >= a.Goal && !done.Contains(a.Id)) Award(a); }
        void Award(Achievement a)
        {
            if (!done.Add(a.Id)) return; Save.done = new int[done.Count]; done.CopyTo(Save.done); int bux = Bank.Pay(a.Bux, Why.Achievement, a.Name, "achievement:" + a.Id); Cheers.Enqueue(new Cheer { Kind = CheerKind.Achievement, Text = a.Name, Note = a.Text, Bux = bux, Xp = a.Xp }); Learn(a.Xp);
        }

        // ---- quests ------------------------------------------------------------------------------------------------

        /// <summary>New day, new quests. Whatever was finished but not collected is paid out first: nobody loses anything by staying away.</summary>
        public void Roll()
        {
            long day = Quests.DayOf(now()), week = Quests.WeekOf(now());
            if (Save.day != day) { if (Save.day != 0) foreach (var q in Quests.ForDay(Save.day)) if (IsDone(q, Save.dayStart)) Claim(q); Save.day = day; Save.dayStart = (long[])Save.stats.Clone(); }
            if (Save.week != week) { if (Save.week != 0) foreach (var q in Quests.ForWeek(Save.week)) if (IsDone(q, Save.weekStart)) Claim(q); Save.week = week; Save.weekStart = (long[])Save.stats.Clone(); }
            if (Daily == null || Daily[0].Key != Quests.ForDay(day)[0].Key) Daily = Quests.ForDay(day); if (Weekly == null || Weekly[0].Key != Quests.ForWeek(week)[0].Key) Weekly = Quests.ForWeek(week);
        }
        long Since(Quest q, long[] start) => Save.stats[(int)q.Stat] - start[(int)q.Stat]; bool IsDone(Quest q, long[] start) => Since(q, start) >= q.Goal;
        public int Progress(Quest q) => (int)Math.Min(q.Goal, Since(q, q.Weekly ? Save.weekStart : Save.dayStart));
        public bool IsDone(Quest q) => Progress(q) >= q.Goal; public bool IsClaimed(Quest q) => Bank.WasPaid("quest:" + q.Key);
        public bool Claim(Quest q)
        {
            if (Bank.WasPaid("quest:" + q.Key) || !IsDone(q, q.Weekly ? Save.weekStart : Save.dayStart)) return false; int bux = Bank.Pay(q.Bux, Why.Quest, q.Text, "quest:" + q.Key); if (bux == 0) return false;
            Cheers.Enqueue(new Cheer { Kind = CheerKind.QuestDone, Text = "QUEST DONE", Note = q.Text, Bux = bux, Xp = q.Xp }); Learn(q.Xp); Count(Stat.QuestsDone); return true;
        }

        // ---- fish --------------------------------------------------------------------------------------------------

        public int CountOf(int species) { foreach (var r in Save.fish) if (r.id == species) return r.count; return 0; }
        public bool TryRecord(int species, out FishRecord r) { foreach (var x in Save.fish) if (x.id == species) { r = x; return true; } r = default; return false; }

        /// <summary>Writes a catch into the fish book. The key makes sure the same fish is never counted twice.</summary>
        public CatchNews Caught(int species, int rarity, int places, int grams, int xp, bool night, bool rain, bool clean, string key)
        {
            var news = new CatchNews(); if (!Bank.Once("catch:" + key)) return news; bool junk = rarity == 7; int at = Array.FindIndex(Save.fish, r => r.id == species); news.First = at < 0;
            if (at < 0) { Array.Resize(ref Save.fish, Save.fish.Length + 1); at = Save.fish.Length - 1; Save.fish[at] = new FishRecord { id = (ushort)species, least = grams, most = grams, first = now() }; } else news.Record = grams > Save.fish[at].most;
            var rec = Save.fish[at]; rec.count++; rec.least = Math.Min(rec.least, grams); rec.most = Math.Max(rec.most, grams); Save.fish[at] = rec;
            if (!junk) { Count(Stat.FishCaught); if (news.First) Count(Stat.SpeciesFound); long was = Save.stats[(int)Stat.KilosCaught]; Reach(Stat.HeaviestGrams, grams); grammes += grams; if (grammes >= 1000) { Count(Stat.KilosCaught, grammes / 1000); grammes %= 1000; } if (night) Count(Stat.AtNight); if (rain) Count(Stat.InRain); if (clean) Count(Stat.CleanCatches); }
            Count((Stat)((int)Stat.Common + rarity)); for (int b = 0; b < 8; b++) if ((places & 1 << b) != 0) { Count((Stat)((int)Stat.FromShore + b)); break; }
            if (news.First && Achievements.Find(100000 + species) is Achievement a) Award(a); news.Xp = news.First && !junk ? xp * 3 : news.Record ? xp * 3 / 2 : xp; Learn(news.Xp); return news;
        }
        int grammes;

        // ---- things to own -----------------------------------------------------------------------------------------

        public bool OwnsGear(ushort id) => Array.IndexOf(Save.gear, id) >= 0; public bool Owns(ushort cosmetic) => Array.IndexOf(Save.owned, cosmetic) >= 0;
        static ushort[] With(ushort[] a, ushort x) { Array.Resize(ref a, a.Length + 1); a[a.Length - 1] = x; return a; }
        public Bought BuyGear(ushort id, int price, string name) { if (OwnsGear(id)) return Bought.Already; var r = Bank.Take(price, name); if (r == Bought.Done) { Save.gear = With(Save.gear, id); Count(Stat.GearOwned); } return r; }
        public Bought BuyCosmetic(ushort id, int price, string name) { if (Owns(id)) return Bought.Already; var r = Bank.Take(price, name); if (r == Bought.Done) { Save.owned = With(Save.owned, id); Count(Stat.CosmeticsOwned); } return r; }
        /// <summary>For prizes. Costs nothing and says whether it was new.</summary>
        public bool Give(ushort cosmetic) { if (Owns(cosmetic)) return false; Save.owned = With(Save.owned, cosmetic); Count(Stat.CosmeticsOwned); return true; }
        public bool Likes(ushort cosmetic) => Array.IndexOf(Save.favourites, cosmetic) >= 0;
        public void Like(ushort cosmetic) { Save.favourites = Likes(cosmetic) ? Array.FindAll(Save.favourites, x => x != cosmetic) : With(Save.favourites, cosmetic); Touch(); }
        /// <summary>How many outfits can be kept for later.</summary>
        public const int OutfitPlaces = 6;
        public Outfit OutfitAt(int place) => place >= 0 && place < Save.outfits.Length && Save.outfits[place] != null && Save.outfits[place].worn.Length > 0 ? Save.outfits[place] : null;
        public void KeepOutfit(int place, ushort[] worn, int r, int g, int b)
        {
            if (place < 0 || place >= OutfitPlaces) return; int had = Save.outfits.Length; if (had <= place) { Array.Resize(ref Save.outfits, place + 1); for (int i = had; i <= place; i++) Save.outfits[i] = new Outfit(); }
            Save.outfits[place] = new Outfit { name = (place + 1).ToString(), worn = (ushort[])worn.Clone(), r = r, g = g, b = b }; Touch();
        }
        public Bought BuyBait(int kind, int price, int many, string name) { var r = Bank.Take(price * many, many + " X " + name); if (r == Bought.Done) { Save.bait[kind] += many; Touch(); } return r; }
        /// <summary>One bait fewer. Bread never runs out.</summary>
        public bool UseBait() { if (Save.baitOn == 0) return true; if (Save.bait[Save.baitOn] <= 0) { Save.baitOn = 0; Touch(); return false; } Save.bait[Save.baitOn]--; if (Save.bait[Save.baitOn] == 0) Save.baitOn = 0; Touch(); return true; }

        public bool Keep(CoolFish f, int room) { if (Save.cooler.Length >= room) return false; foreach (var x in Save.cooler) if (x.key == f.key) return false; Array.Resize(ref Save.cooler, Save.cooler.Length + 1); Save.cooler[Save.cooler.Length - 1] = f; Touch(); return true; }
        public bool TakeOut(string key, out CoolFish f) { int i = Array.FindIndex(Save.cooler, x => x.key == key); f = default; if (i < 0) return false; f = Save.cooler[i]; var l = new List<CoolFish>(Save.cooler); l.RemoveAt(i); Save.cooler = l.ToArray(); Touch(); return true; }
        /// <summary>A fish of ours is lying about, and later it no longer is.</summary>
        public void Loose(CoolFish f) { Tidy(f.key); Array.Resize(ref Save.loose, Save.loose.Length + 1); Save.loose[Save.loose.Length - 1] = f; Touch(); }
        public void Tidy(string key) { int i = Array.FindIndex(Save.loose, x => x.key == key); if (i < 0) return; var l = new List<CoolFish>(Save.loose); l.RemoveAt(i); Save.loose = l.ToArray(); Touch(); }
        /// <summary>Money for a fish. The fish's own name is the key: it can be sold once, by one player, whatever goes wrong.</summary>
        public int Sell(string key, int price, string name) { int got = Bank.Pay(price, Why.Sale, name, "sold:" + key); if (got > 0) Count(Stat.FishSold); return got; }

        // ---- the training yard -------------------------------------------------------------------------------------

        public bool Knows(int bell) => bell >= 0 && bell < 31 && (Save.bells & 1 << bell) != 0;
        /// <summary>A bell. Ringing always counts, but a move is learned only once.</summary>
        public bool Ring(int bell, string move)
        {
            Count(Stat.Bells); if (bell < 0 || bell >= 31 || Knows(bell)) return false; Save.bells |= 1 << bell; int n = 0; for (int i = 0; i < 31; i++) if (Knows(i)) n++; Bank.Pay(30, Why.Achievement, "LEARNED: " + move, "bell:" + bell); Reach(Stat.BellsKnown, n); Learn(60); return true;
        }

        public RunRecord RunOf(string course) { foreach (var r in Save.runs) if (r.id == course) return r; return new RunRecord { id = course }; }
        /// <summary>A timed run from its pad to its last ring. Finishing pays a little every time, and once each for the first time and every better medal.</summary>
        public RunResult Ran(string course, string name, int millis, int medal, int pay)
        {
            int i = Array.FindIndex(Save.runs, r => r.id == course); if (i < 0) { Array.Resize(ref Save.runs, Save.runs.Length + 1); i = Save.runs.Length - 1; Save.runs[i] = new RunRecord { id = course }; }
            var had = Save.runs[i]; var res = new RunResult { First = had.times == 0, Before = had.best, Record = had.best == 0 || millis < had.best, NewMedal = medal > had.medal }; var mine = had; mine.times++; if (res.Record) mine.best = millis; if (res.NewMedal) mine.medal = medal; Save.runs[i] = mine;
            res.Bux = Bank.Pay(Math.Max(3, pay / 10), Why.Game, name); if (res.First) res.Bux += Bank.Pay(pay, Why.Achievement, name + ", THE FIRST TIME", "run:" + course); for (int m = had.medal + 1; m <= medal; m++) { res.Bux += Bank.Pay(m == 3 ? pay * 2 : m == 2 ? pay : pay / 2, Why.Achievement, name + ", " + (m == 3 ? "GOLD" : m == 2 ? "SILVER" : "BRONZE"), "run:" + course + ":" + m); Count(Stat.Medals); if (m == 3) Count(Stat.GoldMedals); }
            Count(Stat.Runs); if (res.Record && !res.First) Count(Stat.RunRecords); res.Xp = 8 + pay / 5 + (res.First ? pay : 0) + (res.NewMedal ? pay / 2 * medal : 0); Learn(res.Xp); Touch(); return res;
        }

        // ---- the arcade --------------------------------------------------------------------------------------------

        public ScoreRecord ScoreOf(string machine) { foreach (var r in Save.arcade) if (r.id == machine) return r; return new ScoreRecord { id = machine }; }
        /// <summary>A finished game on a machine. grade: 0 played, 1 played well, 2 played very well.</summary>
        public RunResult Played(string machine, string name, int score, int pay, int grade)
        {
            int i = Array.FindIndex(Save.arcade, r => r.id == machine); if (i < 0) { Array.Resize(ref Save.arcade, Save.arcade.Length + 1); i = Save.arcade.Length - 1; Save.arcade[i] = new ScoreRecord { id = machine }; }
            var had = Save.arcade[i]; var res = new RunResult { First = had.times == 0, Before = had.best, Record = score > had.best }; had.times++; if (res.Record) had.best = score; Save.arcade[i] = had; if (pay > 0) res.Bux = Bank.Pay(pay, Why.Game, name); for (int g = 1; g <= grade; g++) res.Bux += Bank.Pay(g * 40, Why.Achievement, name + (g == 2 ? ", A GREAT GAME" : ", A GOOD GAME"), "arcade:" + machine + ":" + g);
            Count(Stat.Games); if (res.Record && !res.First) Count(Stat.ArcadeRecords); if (grade >= 2) Count(Stat.ArcadeGreats); res.Xp = 5 + pay; Learn(res.Xp); Touch(); return res;
        }
        public bool HasToy(int kind) => kind >= 0 && kind < 31 && (Save.toys & 1 << kind) != 0;
        /// <summary>A toy came down the chute. True when it is one we did not have.</summary>
        public bool Toy(int kind, string name)
        {
            Count(Stat.ToysWon); if (kind < 0 || kind >= 31 || HasToy(kind)) return false; Save.toys |= 1 << kind; int n = 0; for (int i = 0; i < 31; i++) if (HasToy(i)) n++; Bank.Pay(15, Why.Achievement, "NEW TOY: " + name, "toy:" + kind); Reach(Stat.ToyKinds, n); Learn(30); return true;
        }

        // ---- pets ----
        /// <summary>The one everybody has from the start.</summary>
        public const byte FirstPet = 1; const byte NoPet = 255;
        /// <summary>Which pet is along, 0 for none.</summary>
        public byte PetOn => Save.petOn == NoPet ? (byte)0 : Save.petOn == 0 || !HasPet(Save.petOn) ? FirstPet : Save.petOn;
        public bool HasPet(int id) { if (id == FirstPet) return true; foreach (var p in Save.pets) if (p.id == id) return true; return false; }
        public PetRecord PetOf(int id) { foreach (var p in Save.pets) if (p.id == id) { var r = p; r.name ??= ""; return r; } return new PetRecord { id = (byte)id, name = "" }; }
        public int PetCount { get { int n = 1; foreach (var p in Save.pets) if (p.id != FirstPet) n++; return n; } }
        void Put(PetRecord r) { int i = Array.FindIndex(Save.pets, p => p.id == r.id); if (i < 0) { i = Save.pets.Length; Array.Resize(ref Save.pets, i + 1); } Save.pets[i] = r; Touch(); }
        public Bought BuyPet(byte id, int price, string name) { if (HasPet(id)) return Bought.Already; var b = Bank.Take(price, name); if (b == Bought.Done) GivePet(id); return b; }
        public bool GivePet(byte id) { if (HasPet(id)) return false; Put(new PetRecord { id = id, name = "" }); Reach(Stat.PetsOwned, PetCount); return true; }
        public void TakePet(byte id) { if (id != 0 && !HasPet(id)) return; if (id == 0) Save.petLast = PetOn; Save.petOn = id == 0 ? NoPet : id; Touch(); }
        /// <summary>The one that was along before we left it at home.</summary>
        public byte LastPet => HasPet(Save.petLast) ? Save.petLast : FirstPet;
        /// <summary>A new coat, hat or name. How much it likes us is not ours to change.</summary>
        public void DressPet(PetRecord r) { if (!HasPet(r.id)) return; r.hearts = PetOf(r.id).hearts; if (PetJoys.Level(r.hearts) < PetJoys.CoatAt(r.coat)) r.coat = 0; Put(r); }
        /// <summary>Something nice happened between us. Says how many hearts it was worth: every day has its limit.</summary>
        public int Befriend(byte id, PetJoy what, int much)
        {
            if (!HasPet(id) || much <= 0) return 0; long today = Quests.DayOf(now()); if (Save.petDay != today) { Save.petDay = today; Save.petToday = new int[3]; } much = Math.Min(much, PetJoys.PerDay[(int)what] - Save.petToday[(int)what]); if (much <= 0) return 0; Save.petToday[(int)what] += much; var r = PetOf(id); r.hearts += much; Put(r); Reach(Stat.PetFriends, PetJoys.Level(r.hearts)); return much;
        }

        /// <summary>A secret place or thing. Only the first time counts.</summary>
        public bool Found(string secret, int bux) { if (Array.IndexOf(Save.secrets, secret) >= 0) return false; Array.Resize(ref Save.secrets, Save.secrets.Length + 1); Save.secrets[Save.secrets.Length - 1] = secret; Bank.Pay(bux, Why.Secret, secret, "secret:" + secret); Count(Stat.Secrets); Learn(100); return true; }
    }
}
