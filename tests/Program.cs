using AniWikiExact;
using UnityEngine;
using TMPro;

// Fictional values. Nothing in these tests asserts a specific species' requirements.
int passed = 0;
void Check(bool result, string title)
{
    if (!result) throw new Exception("Failed: " + title);
    ++passed;
    Console.WriteLine("OK " + title);
}
var plugin = new Plugin();
var section = new EvolutionSection();
var arrows = new RectTransform();
var bodies = new RectTransform();
var form = new FormData { Type1 = EmoTypes.HORRENS };
var entries = Player.PlayerState.Entries;
entries.Add(new AniWikiEntry(Guid.Parse(form._guid).ToString("N").ToUpperInvariant(), true));
var initial = entries.ToArray();
var previous = arrows.Append().Label("By Level");
TextMeshProUGUI[] Show(params string[] labels)
{
    int first = arrows.childCount;
    section.Draw = (a,b) => {
        foreach (var label in labels) { a.Append().Label(label); b.Append(); }
    };
    section.CreateEvolutionsForData(form, arrows, bodies);
    return arrows.Children.Skip(first).Select(a => a.Captions.Single()).ToArray();
}
var basic = new EvolveByLevel { Level = 17 };
var time = new EvolveByLevelWithParameters { Level = 34, EvolveByNight = true };
string itemID=Guid.NewGuid().ToString(), roomID=Guid.NewGuid().ToString();
var item = new EvolveByItem { Level = 11, Item = new(itemID) };
var trait = new EvolveByTraitUsage { RequiredUsageCount = 8 };
var catches = new EvolveChompuff { RequiredAnimonCaught = 3 };
GameMaster.ItemDatabase.Add(itemID, new("key", "Pebble", "", itemID));
GameMaster.MapDatabase.Add(roomID, new("", "", "Cave", roomID));
try
{
    plugin.Load();
    int startup=plugin.Log.Lines.Count;
    form.Evolutions = new() { basic, time, item, trait, catches };
    var labels = Show("By Level", "By\nLevel +", "Through Item", "Through Trait", "Special");
    Check(labels[0].text == "Level 17", "simple level");
    Check(labels[1].text == "Level 34\n+ Night", "conditional level");
    Check(labels[2].text == "Level 11 +\nPebble", "item from database");
    Check(labels[3].text == "Horrens Trait\n8 uses", "source attribute and use count");
    Check(labels[4].text == "Catch 3\nAnimon\nin battle", "capture counter");
    Check(previous.text == "By Level" && !previous.enableAutoSizing, "previous column contents left alone");
    Check(labels.All(x => x.enableAutoSizing && x.fontSizeMax > 32 && x.fontSizeMax <= 38.41f), "fit on new labels only");
    Check(form.Evolutions.SequenceEqual(new EvolutionMethod[] { basic,time,item,trait,catches }),
        "same source methods and order");
    Check(plugin.Log.Lines.Count==startup,"ordinary game has no per-card diagnostics or condition logs");
    AppDomain.CurrentDomain.SetData("LumenTale.AniWikiFrames.Rendered.1",new Action<EvolutionSection,int>((p,r)=>{}));
    form.Evolutions = new() { time };
    time.EvolveByDay = true;
    Check(Show("By Level+")[0].text == "By Level+", "conflicting times");
    time.EvolveByNight = false;
    time.EvolveByWeather = time.EvolveByHiddenType = time.EvolveByArea = true;
    time.RequiredWeather = Weathers.HeavyRain;
    time.RequiredHiddenType = EleTypes.FIRE;
    time.RequiredArea = new(roomID);
    Check(Show("By Level+")[0].text == "Level 34\n+ Day\n+ Heavy rain\n+ Hidden type: Fire\n+ Cave", "combined flags");
    GameMaster.MapDatabase[roomID]=new("key","","Wrong place",itemID);
    Check(Show("By Level+")[0].text=="By Level+","wrong fallback map does not replace a real location");
    GameMaster.MapDatabase[roomID]=new("key","","MAP_UNTRANSLATED",roomID);
    Check(Show("By Level+")[0].text=="By Level+","raw map key does not appear on an arrow");
    GameMaster.MapDatabase[roomID]=new("key","","Cave",Guid.Parse(roomID).ToString("N").ToUpperInvariant());
    Check(Show("By Level+")[0].text.EndsWith("+ Cave"),"equivalent map GUID formats resolve the same record");
    var areaId=Guid.NewGuid().ToString();
    GameMaster.MapDatabase[areaId]=new("area","","Area 12",areaId);
    var peak=new EvolveByLevelWithParameters { Level=36,EvolveByArea=true,RequiredArea=new(roomID) };
    var area12=new EvolveByLevelWithParameters { Level=36,EvolveByArea=true,RequiredArea=new(areaId),EvolutionTarget=peak.EvolutionTarget };
    GameMaster.MapDatabase[roomID]=new("peak","","Suvius Peak",roomID);
    form.Evolutions=new(){peak,peak,area12,peak,area12};
    Check(Show("By Level +")[0].text=="Level 36 in\nSuvius Peak\nor Area 12",
        "Rushog replay: five map records retain exactly two location names");
    GameMaster.MapDatabase[areaId]=new("area","","Area 12",roomID);
    var partial=Show("By Level +")[0];
    Check(partial.text=="By Level +" && !partial.enableAutoSizing,
        "one mismatched area leaves whole alternative group untouched");
    form.Evolutions=new(){time};
    time.RequiredArea = new("missing");
    Check(Show("By Level+")[0].text == "By Level+", "unresolved enabled field never omitted");
    form.Evolutions = new() { new EvolveByLevelWithParameters { Level=28 } };
    Check(Show("By Level +")[0].text=="By Level +", "missing level modifiers cannot be reported as a plain level");
    form.Evolutions = new() { basic };
    var composite=Show("By\nLevel +")[0];
    Check(composite.text=="By\nLevel +" && !composite.enableAutoSizing,
        "known form does not discard the plus sign on a mismatched level");
    Check(Show("By Level")[0].text=="Level 17","plain label still takes a plain level");
    var alt = new EvolveByLevel { Level = 42, EvolutionTarget = basic.EvolutionTarget };
    form.Evolutions = new() { basic, item, alt, alt };
    var pair = Show("By Level", "Through Item");
    Check(pair[0].text == "Level 17\nor Level 42" && pair[1].text == "Level 11 +\nPebble",
          "same-target alternatives, duplicate and second target with same form name");
    form.Evolutions.Add(new EvolveByLevelQuidvil { Level = 12, EvolutionTarget = basic.EvolutionTarget });
    pair = Show("By Level", "Through Item");
    Check(pair[0].text == "By Level" && pair[1].text == "Level 11 +\nPebble", "unsupported alternative isolated");
    form.Evolutions = new() { new EvolveByLevelKinedge { Level = 8 }, new EvolveByItemToypette { Level = 9, Item = item.Item } };
    pair = Show("By Level", "Through Item");
    Check(pair[0].text == "By Level" && pair[1].text == "Through Item", "subclasses not treated as parents");
    form.Evolutions = new() { basic, item };
    Check(Show("By Level")[0].text == "By Level", "unexpected row count");
    form.Evolutions = new() { basic };
    section.Container.activeSelf = false;
    var locked = Show("By Level")[0];
    Check(locked.text == "By Level" && !locked.enableAutoSizing && !section.Container.activeSelf, "locked section");
    section.Container.activeSelf = true;
    section.Placeholder.gameObject.activeSelf = true;
    Check(Show("By Level")[0].text == "By Level", "placeholder");
    section.Placeholder.gameObject.activeSelf = false;
    arrows.activeSelf = false;
    Check(Show("By Level")[0].text == "By Level", "closed arrow column");
    arrows.activeSelf = true;
    basic.Level = 71;
    foreach (var mask in new[] {"???", "", "Unknown", "Through Trait", "Other mod", "Par niveau"})
        Check(Show(mask)[0].text == mask, "unrecognized or mismatched: " + mask);
    Check(!plugin.Log.Lines.Any(m => m.Contains("71")), "no conditions logged for masked/mismatched text");
    basic.Level = 17;
    var knownId = form._guid;
    form._guid = Guid.NewGuid().ToString();
    Check(Show("By Level")[0].text == "By Level" && entries.Count == 1, "no entry is created");
    entries.Add(new AniWikiEntry(form._guid, false));
    Check(Show("By Level")[0].text == "By Level", "unseen form with same name");
    entries.RemoveAt(1);
    form._guid = knownId;
    section.Draw = (a,b) => { var root = a.Append(); root.Label("By Level"); root.Label("By Level"); b.Append(); };
    section.CreateEvolutionsForData(form, arrows, bodies);
    Check(arrows.Children.Last().Captions.All(x => x.text == "By Level"), "ambiguous TMP captions");
    section.Draw = (a,b) => { var t = a.Append().Label("By Level"); t.gameObject.activeSelf = false; b.Append(); };
    section.CreateEvolutionsForData(form, arrows, bodies);
    Check(arrows.Children.Last().Captions[0].text == "By Level", "inactive caption");
    section.Draw = (a,b) => {
        var q = a.Append().Label("By Level");
        q.enableAutoSizing = true;
        q.fontSizeMax = 23;
        b.Append();
    };
    section.CreateEvolutionsForData(form, arrows, bodies);
    var sized = arrows.Children.Last().Captions[0];
    Check(sized.text == "Level 17" && sized.fontSizeMax > 32, "bump the ceiling even when original TMP auto-fit was enabled");
    form.Evolutions = new() { new EvolveByLevel { Level = 41, EvolutionTarget = null } };
    Check(Show("By Level")[0].text == "By Level", "missing target");
    form.Evolutions = new() { basic };
    section.Draw = (a,b) => { a.Append().Label("By Level"); };
    section.CreateEvolutionsForData(form, arrows, bodies);
    Check(arrows.Children.Last().Captions[0].text == "By Level", "missing body");
    form.Evolutions = new() { trait };
    form.Type1 = EmoTypes.FUROR;
    trait.RequiredUsageCount = 1;
    Check(Show("Through Trait")[0].text == "Furor Trait\n1 use", "no constant for trait type or count");
    Check(Show("By Trait Use")[0].text == "Furor Trait\n1 use", "Ogiemask caption from live log");
    trait.RequiredUsageCount = 13;
    Check(Show("By\nTrait  Use")[0].text=="Furor Trait\n13 uses", "wrapped By Trait Use with variable count");
    Check(Show("By Trait Use?")[0].text=="By Trait Use?", "masked trait unchanged");
    trait.RequiredUsageCount = 0;
    Check(Show("Through Trait")[0].text == "Through Trait", "invalid count");
    form.Type1 = (EmoTypes)123;
    trait.RequiredUsageCount = 6;
    Check(Show("By Trait Use")[0].text == "Trait\n6 uses", "unknown emotion never printed as ID");
    form.Type1 = EmoTypes.NONE;
    Check(Show("By Trait Use")[0].text == "Trait\n6 uses", "use count without a base emotion");
    var areaA = Hints.Parameters(36,false,false,null,null,"Suvius Peak");
    var areaB = Hints.Parameters(36,false,false,null,null,"Area 12");
    Check(Hints.Combine(new[] {areaA,areaA,areaB,areaA,areaB})?.Text == "Level 36 + (Suvius Peak or Area 12)", "Rushog same-level alternatives from live log");
    Check(Hints.Combine(new[] {areaA,Hints.Parameters(37,false,false,null,null,"Area 12")})?.Text=="Level 36 + Suvius Peak or Level 37 + Area 12", "different levels preserved");
    Check(Hints.Combine(new[] {areaA,Hints.Parameters(36,true,false,null,null,"Area 12")})?.Text=="Level 36 + Suvius Peak or Level 36 + Night + Area 12", "mixed conditions preserved");
    var rush = Hints.Combine(new[] {areaA,areaA,areaB,areaA,areaB});
    Check(rush!.Label == "Level 36 in\nSuvius Peak\nor Area 12", "keep both places on their own lines");
    Check(Hints.Parameters(28,true,false,null,null,null)?.Label == "Level 28\n+ Night", "Almyuna night stays together");
    Check(Hints.Item(25,"Lampalite")?.Label == "Level 25 +\nLampalite", "Lampecko two-line label");
    Check(Hints.Trait(20,"Horrens")?.Label == "Horrens Trait\n20 uses", "Ogiemask count with unit");
    Check(Hints.Trait(20,"Felicis")?.Label == "Felicis Trait\n20 uses", "Puffella keeps type, condition and count");
    Check(Hints.Item(30,"Candleshroom")?.Label=="Level 30 +\nCandleshroom", "Owaxle item gets the full line");
    Check(Hints.Item(30,"Candleshroom")?.Text=="Level 30 + Candleshroom", "log condition unchanged");
    Check(Hints.Item(0,"Candleshroom")?.Label=="Candleshroom", "standalone item has no trailing operator");
    Check(Hints.Item(25,"Lampalite",0)?.Label=="Level 25 +\nLampalite\nIn bag: 0", "zero is a valid stock count");
    Check(Hints.Item(30,"Candleshroom",2)?.Label=="Level 30 +\nCandleshroom\nIn bag: 2", "long item and bag count");
    Check(Hints.Item(30,"Candleshroom",2)?.Text=="Level 30 + Candleshroom", "stock is not an extra requirement");
    Check(Hints.Item(0,"Pebble",5)?.Label=="Pebble\nIn bag: 5", "item without a level");
    Check(Hints.Combine(new[] {areaA, areaB, Hints.Parameters(36,false,false,null,null,"Cave")})?.Label
        == "Level 36 in\nSuvius Peak\nor Area 12\nor Cave", "three areas share one level");
    Check(Hints.Combine(new[] {areaA,Hints.Item(5,"Pebble")})==null, "do not misidentify mixed types of alternatives");
    form.Evolutions = new() { item };
    var bag = new Inventory();
    Player.Inventory = bag;
    var pebble = GameMaster.ItemDatabase[itemID];
    GameMaster.ItemDatabase[itemID]=new("wrong","Pebble","",roomID);
    Check(Show("Through Item")[0].text=="Through Item","same translation on wrong asset is rejected");
    GameMaster.ItemDatabase[itemID]=new("wrong","ITEM_ASSET_KEY","",itemID);
    Check(Show("Through Item")[0].text=="Through Item","untranslated item key is not a name");
    GameMaster.ItemDatabase[itemID]=new("wrong","Pebble","","");
    Check(Show("Through Item")[0].text=="Through Item","missing item identity cannot certify the item");
    GameMaster.ItemDatabase[itemID]=new("lamp","Lampalite","",Guid.Parse(itemID).ToString("B"));
    var lamp=new EvolveByItem { Level=25,Item=new(itemID) };
    form.Evolutions=new(){lamp};
    Check(Show("Through Item")[0].text=="Level 25 +\nLampalite","Lampecko replay: exact item under equivalent GUID formatting");
    form.Evolutions=new(){item};
    GameMaster.ItemDatabase[itemID]=pebble;
    bag.Stock[new Resource("key2","Pebble","")] = 91;
    string ItemLabel() => Show("Through Item")[0].text;
    const string plainItem = "Level 11 +\nPebble";
    Check(ItemLabel()==plainItem && bag.Reads==0,"null party skips inventory lookup");
    Player.Party=new();
    Check(ItemLabel()==plainItem && bag.Reads==0,"empty party skips inventory lookup");
    Player.Party.Add(new Animon { formData=new FormData() });
    Check(ItemLabel()==plainItem && bag.Reads==0,"same name but different form gets no inventory status");
    Player.Party.Add(new Animon { formData=form });
    Check(ItemLabel()==plainItem+"\nIn bag: 0","no count from a different item with the same name");
    bag.Stock[pebble] = 4;
    Check(ItemLabel()==plainItem+"\nIn bag: 4","fresh bag count on card revisit");
    int previousReads=bag.Reads;
    Player.Party.Add(new Animon { _formData=knownId });
    Check(ItemLabel()==plainItem && bag.Reads==previousReads,"duplicate party match skips inventory");
    Player.Party.RemoveRange(1,2);
    Check(ItemLabel()==plainItem && bag.Reads==previousReads,"leaving party hides inventory immediately on revisit");
    Player.Party.Add(new Animon { _formData=knownId });
    Check(ItemLabel()==plainItem+"\nIn bag: 4","serialized exact party form restores item count");
    bag.Stock[pebble] = -1;
    Check(ItemLabel()==plainItem,"invalid bag count drops only the extra line");
    bag.Fail = true;
    Check(ItemLabel()==plainItem,"inventory read failure retains requirement");
    bag.Fail = false;
    bag.Stock[pebble] = 7;
    int reads = bag.Reads;
    Check(Show("???")[0].text=="???" && Show("Through Trait")[0].text=="Through Trait"
        && bag.Reads==reads,"no inventory reads for masks or mismatched captions");
    Check(bag.Stock[pebble]==7 && bag.Stock.Count==2,"no item changed");
    Player.Inventory = null;
    Check(ItemLabel()==plainItem,"no bag means no stock line");
    form.Evolutions = new() { trait };
    form.Type1 = EmoTypes.HORRENS;
    trait.RequiredUsageCount = 20;
    var counters = new List<EvolutionData>{ new("other",new(9)), new("uses",new(3)) };
    var mine = new Animon { _formData=knownId, formData=form, EvolutionDatas=counters };
    var stranger = new Animon { formData=new FormData(), EvolutionDatas=new(){new("uses",new(18))} };
    Player.Party = new() { stranger };
    string Uses() => Show("By Trait Use")[0].text;
    const string plainTrait = "Horrens Trait\n20 uses";
    Check(Uses()==plainTrait && trait.Reads==0, "other form, same species cannot supply progress");
    Player.Party.Add(mine);
    Check(Uses()=="Horrens Trait\n3/20 uses\n17 left", "one party member, correct key");
    mine.formData=null;
    mine._formData=Guid.Parse(knownId).ToString("N").ToUpperInvariant();
    counters[1] = new("uses",new(0));
    Check(Uses()=="Horrens Trait\n0/20 uses", "actual zero, alternate GUID format and no cache");
    mine.formData=form;
    mine._formData=null;
    counters[1] = new("uses",new(20));
    Check(Uses()=="Horrens Trait\n20/20 uses\nGoal met", "cached exact form without serialized id");
    mine._formData=Guid.NewGuid().ToString();
    Check(Uses()==plainTrait,"conflicting form references");
    mine._formData=knownId;
    Player.Party.Add(new Animon { formData=form });
    Check(Uses()==plainTrait,"two active members of same form are ambiguous");
    Player.Party.RemoveAt(2);
    mine.EvolutionDatas=null;
    Check(Uses()==plainTrait,"no saved list");
    mine.EvolutionDatas=counters;
    counters.RemoveAt(1);
    Check(Uses()==plainTrait,"no matching key never displays a fabricated zero");
    counters.Add(new("uses",new(7)));
    counters.Add(new("uses",new(5)));
    Check(Uses()==plainTrait,"ambiguous saved counter");
    counters.RemoveAt(2);
    counters[1] = new("uses",new("7"));
    Check(Uses()==plainTrait,"no conversion of unrelated value types");
    counters[1] = new("uses",new(-1));
    Check(Uses()==plainTrait,"invalid progress ignored");
    counters[1] = new("uses",new(9L));
    Check(Uses()=="Horrens Trait\n9/20 uses\n11 left","boxed long accepted without parsing arbitrary text");
    counters[1] = new("uses",new(long.MaxValue));
    Check(Uses()==plainTrait,"out-of-range counter ignored");
    counters[1] = new("uses",new(8));
    trait.Keys["extra"]=0;
    Check(Uses()==plainTrait,"multiple possible trait keys");
    trait.Keys.Remove("extra");
    trait.Fail=true;
    Check(Uses()==plainTrait, "tracked key unavailable, base condition retained");
    trait.Fail=false;
    reads=trait.Reads;
    Check(Show("???")[0].text=="???" && Show("Through Item")[0].text=="Through Item" && trait.Reads==reads,
        "no progress read on masked or mismatched trait");
    Check(Uses()=="Horrens Trait\n8/20 uses\n12 left" && counters.Count==2 && (int)counters[1].Value!.Value==8,
        "latest progress read without modifying counters");
    Player.Party=null;
    Check(Uses()==plainTrait,"no party data");
    // Reproduce the 0.1.6 test where a stored Puffella supplied 1/20,
    // a party Ogiemask supplied 14/20 and three level arrows showed personal data.
    mine.Level = 23;
    counters[1] = new("uses",new(14));
    var home = new Storage();
    Player.Anispace = home;
    var stored = new Animon { formData=form, Level=25, EvolutionDatas=new(){new("uses",new(1)),new("catches",new(2))} };
    home.Stored.Add(stored);
    Player.Party = new() { stranger };
    Check(Uses()==plainTrait && home.Reads==0, "no storage access on a seen-only form");
    entries[0] = entries[0] with { Caught=true };
    const string fourteen = "Horrens Trait\n14/20 uses\n6 left";
    Check(Uses()==plainTrait && home.Reads==0,"one stored match still gives the basic requirement only");
    Player.Party.Add(mine);
    Check(Uses()==fourteen && home.Reads==0,"one party member supplies progress even with a stored copy");
    Player.Party.Add(new Animon { formData=form });
    Check(Uses()==plainTrait && home.Reads==0,"two active matches never borrow a stored counter");
    Player.Party.RemoveRange(1,2);
    Check(Uses()==plainTrait,"reopening with another party removes progress and remainder");
    Player.Party.Add(mine);
    Check(Uses()==fourteen,"re-adding the exact member restores live progress");
    Player.Party.Remove(mine);
    form.Evolutions = new(){basic};
    Check(Show("By Level")[0].text=="Level 17","stored level hidden");
    Player.Party.Add(mine);
    Check(Show("By Level")[0].text=="Level 17","party level above target hidden");
    mine.Level=7;
    Check(Show("By Level")[0].text=="Level 17" && Animon.LevelReads==0,"party level below target never read");
    mine.formData=null;
    Check(Show("By Level")[0].text=="Level 17","serialized party match never adds personal level");
    mine.formData=form;
    form.Evolutions = new(){catches};
    Check(Show("Special")[0].text=="Catch 3\nAnimon\nin battle","no trait or storage count for a catch rule");
    counters.Add(new("catches", new(2)));
    Check(Show("Special")[0].text=="Caught\n2/3\nin battle\n1 left","catch progress uses only active member and catch key");
    Player.Party.Remove(mine);
    Check(Show("Special")[0].text=="Catch 3\nAnimon\nin battle","catch progress vanishes after party change");
    counters.RemoveAt(2);
    // Test the defeat method independently of the species and the evolution
    // target. Only a seen exact opponent form can be resolved.
    var foe=new FormData{ Species="Example", FormName="Base Form" };
    var defeat=new EvolveByCimitrickDefeated { RequiredDefeatCount=5, RequiredDefeat=new(foe._guid) };
    form.Evolutions=new(){defeat};
    var forms=GameMaster.FormDatabase;
    forms[foe._guid]=foe;
    string DefeatLabel() => Show("Special")[0].text;
    const string plainDefeat="Defeat\nExample\nBase Form\n5 times";
    Player.Party.Add(mine);
    counters.Add(new("defeats",new(2)));
    Check(DefeatLabel()=="Special" && forms.Reads==0 && defeat.Reads==0,
        "unseen opponent never looked up, no battle counter read");
    entries.Add(new AniWikiEntry(foe._guid,false));
    Check(DefeatLabel()=="Special" && forms.Reads==0, "empty entry does not disclose required form");
    entries[1]=entries[1] with { Seen=true };
    Check(Show("???")[0].text=="???" && Show("By Level")[0].text=="By Level" &&
        defeat.Reads==0 && forms.Reads==0,"special rule gated on explicit caption");
    section.Container.activeSelf=false;
    Check(DefeatLabel()=="Special" && forms.Reads==0,"closed section does not consult the opponent database");
    section.Container.activeSelf=true;
    Check(DefeatLabel()=="Defeat\nExample\nBase Form\n2/5 times" && forms.Reads==1 && defeat.Reads==1,
        "source member supplies its own defeat key for the exact known opponent");
    Player.Party.Add(new Animon { formData=form });
    Check(DefeatLabel()==plainDefeat && defeat.Reads==1,"two party matches hide defeat progress");
    Player.Party.RemoveRange(1,2);
    Player.Party.Add(new Animon{formData=foe, EvolutionDatas=new(){new("defeats",new(4))}});
    Check(DefeatLabel()==plainDefeat && defeat.Reads==1,"opponent in party cannot supply source progress");
    Player.Party.RemoveAt(1);
    counters.RemoveAt(2);
    foe.FormName="Furor";
    defeat.RequiredDefeatCount=1;
    Check(DefeatLabel()=="Defeat\nExample\nFuror\n1 time","variant and singular count come from live data");
    defeat.RequiredDefeatCount=0;
    Check(DefeatLabel()=="Special","invalid defeat requirement fails closed");
    defeat.RequiredDefeatCount=5;
    forms[foe._guid]=new FormData { PrivateName=true };
    Check(DefeatLabel()=="Special","mismatched form id rejected before accessing name");
    forms[foe._guid]=foe;
    foreach(var badName in new[]{"SPECIES_ID","<img=1>","Missing translation","???","", "NotAFittingOpponentName"})
    {
        foe.Species=badName;
        Check(DefeatLabel()=="Special","invalid opponent name retained original label: "+badName);
    }
    foe.Species="Example";
    foe.FormName="";
    Check(DefeatLabel()=="Special","never show an ambiguous species-only defeat condition");
    foe.FormName="Base Form";
    reads=forms.Reads;
    form.Evolutions.Add(new EvolveByCimitrickFusion { EvolutionTarget=defeat.EvolutionTarget });
    Check(DefeatLabel()=="Special" && forms.Reads==reads,"multiple same-target rules never reduced to one kill count");
    form.Evolutions.RemoveAt(1);
    defeat.RequiredDefeat=new(Guid.Empty.ToString());
    Check(DefeatLabel()=="Special" && forms.Reads==reads,"empty form guid rejected");
    defeat.RequiredDefeat=null;
    Check(DefeatLabel()=="Special" && forms.Reads==reads,"missing form reference rejected");
    Check(Hints.Defeat(5,"Example","Base Form",2)?.Text=="Defeat Example (Base Form) 5 times" &&
        !plugin.Log.Lines.Any(line=>line.Contains(foe._guid)), "no saved count or form identifier in requirement");
    entries.RemoveAt(1);
    forms.Clear();
    Check(Hints.Trait(20,"Horrens",21)?.Label=="Horrens Trait\n21/20 uses\nGoal met","never show negative remaining uses");
    Check(Hints.Trait(20,"Horrens",14)?.Text=="Use Horrens Trait 20 times","personal counters do not alter the rule");
    form.Evolutions = new(){trait};
    Check(Show("???")[0].text=="???" && Show("By Level")[0].text=="By Level" && home.Reads==0,
        "no storage access on masked or mismatched arrows");
    Check(home.Stored.SequenceEqual(new[]{stored}) && counters.Count==2 && (int)counters[1].Value!.Value==14,"stored and active data unchanged");
    form.Evolutions = new(){new EvolveByLevelWithParameters { Level=28, EvolveByNight=true }};
    string PhaseLabel() => Show("By Level +")[0].text;
    const string night="Level 28\n+ Night";
    DaylightController.Instance=new();
    DaylightController.Night=true;
    reads=DaylightController.Reads;
    Check(PhaseLabel()==night && DaylightController.Reads==reads,"no phase lookup for stored form");
    Player.Party.Add(mine);
    Check(PhaseLabel()==night && DaylightController.Reads>reads,"Almyuna at night has only two lines even in the party");
    Player.Party.Add(new Animon { formData=form });
    Check(PhaseLabel()==night,"duplicate party match hides optional phase");
    Player.Party.RemoveAt(2);
    DaylightController.Night=false;
    DaylightController.Instance=null;
    Check(PhaseLabel()==night,"no clock in uninitialized scene");
    DaylightController.Instance=new();
    DaylightController.Day=true;
    Check(PhaseLabel()==night+"\nNow: Day","separate current daylight from night requirement");
    DaylightController.Morning=true;
    Check(PhaseLabel()==night+"\nNow: Morning","morning refinement");
    DaylightController.Morning=DaylightController.Day=false;
    DaylightController.Night=true;
    Check(PhaseLabel()==night,"night revisit removes previous time instead of repeating Night");
    DaylightController.Evening=true;
    Check(PhaseLabel()==night+"\nNow: Evening","evening refinement");
    DaylightController.Evening=false;
    DaylightController.Day=true;
    Check(PhaseLabel()==night,"conflicting broad phases omitted");
    DaylightController.Day=DaylightController.Night=false;
    Check(PhaseLabel()==night,"unknown phase omitted");
    DaylightController.Day=true;
    var timed=(EvolveByLevelWithParameters)form.Evolutions.Single();
    timed.EvolveByNight=false;
    timed.EvolveByDay=true;
    Check(PhaseLabel()=="Level 28\n+ Day","matching daylight is not printed twice");
    DaylightController.Day=false;
    DaylightController.Night=true;
    Check(PhaseLabel()=="Level 28\n+ Day\nNow: Night","opposite time still visible on a day requirement");
    timed.EvolveByNight=true;
    timed.EvolveByDay=false;
    DaylightController.Night=false;
    DaylightController.Day=true;
    Player.Party.Remove(mine);
    Check(PhaseLabel()==night,"no stale phase after removal");
    DaylightController.Instance=null;
    Player.Inventory=bag;
    form.Evolutions=new(){item};
    reads=bag.Reads;
    Check(ItemLabel()==plainItem && bag.Reads==reads,"no bag status for an exact match in storage alone");
    Check(Player.StorageReads==0 && home.Reads==0,"no entry into Anispace for any caption");
    Player.Inventory=null;
    Player.Anispace=null;
    Player.Party=null;
    entries[0]=initial[0];
    form.Evolutions=new(){trait};
    var tall=new TextMeshProUGUI {fontSize=26};
    tall.rectTransform.rect=new(200,50);
    CaptionStyle.Apply(tall,Hints.Defeat(5,"Example","Base Form",2)!.Label);
    Check(50-tall.margin.w-tall.margin.y>4*tall.fontSizeMax && tall.margin.x==0 && tall.margin.z==0,
        "four-row label retains column width and extends down at captured dimensions");
    var layout = new TextMeshProUGUI();
    layout.color = new(1,1,1,.4f);
    layout.rectTransform.rect = new(200,50);
    layout.fontSize = 26;
    CaptionStyle.Apply(layout, Hints.Trait(20,"Horrens")!.Label,true);
    float traitHeight=50-layout.margin.w-layout.margin.y;
    Check(Math.Abs(layout.fontSizeMax-35.1f)<.01 && traitHeight>2*35 && traitHeight<3*35 && !layout.enableWordWrapping,
        "inactive Ogiemask: two compact rows at the original 200x50");
    var partyCaption=new TextMeshProUGUI{fontSize=26};
    partyCaption.rectTransform.rect=new(200,50);
    CaptionStyle.Apply(partyCaption,fourteen,true);
    Check(!partyCaption.enableWordWrapping && partyCaption.enableAutoSizing &&
        Math.Abs(50-partyCaption.margin.w-partyCaption.margin.y-traitHeight*1.5f)<.1,
        "active Ogiemask: three auto-sized lines at the same width, including remaining uses");
    var narrowTrait=new TextMeshProUGUI{fontSize=26};
    narrowTrait.rectTransform.rect=new(130,50);
    CaptionStyle.Apply(narrowTrait,fourteen,true);
    Check(narrowTrait.enableWordWrapping,"narrow captions retain wrapping");
    Check(Hints.Trait(20,"Felicis")!.Label.Split('\n').Length==2 && !Show("By Trait Use")[0].enableWordWrapping,
        "Puffella and Ogiemask use one row for trait name in a regular column");
    Check(Hints.Trait(20,"LongEmotion")!.Label=="LongEmotion\nTrait\n20 uses",
        "fallback for a new, longer attribute avoids forcing a wide phrase");
    Check(layout.color.r<.1f && layout.color.b<.25f && layout.color.a==.4f, "dark ink on cyan preserves fade");
    var accent = new TextMeshProUGUI {color = new(1,.8f,0,1)};
    CaptionStyle.Apply(accent, "Level 12");
    Check(accent.color == new Color(1,.8f,0,1) && locked.color==new Color(1,1,1,1),"coloured and locked text left alone");
    layout = new TextMeshProUGUI();
    CaptionStyle.Apply(layout, rush.Label);
    Check(layout.alignment==TextAlignmentOptions.Top && layout.margin.w<0 && layout.margin.x==0 && layout.margin.z==0,
        "read down only, no intrusion into adjacent cards");
    Check(layout.rectTransform.rect.height-layout.margin.w-layout.margin.y>3*layout.fontSizeMax,
        "room for all three lines");
    Check(layout.enableWordWrapping && layout.fontSizeMin>0 && layout.fontSizeMin<layout.fontSizeMax, "font can fit");
    layout = new TextMeshProUGUI();
    layout.rectTransform.rect = new(0,0);
    CaptionStyle.Apply(layout, rush.Label);
    Check(layout.margin.w==0 && layout.fontSizeMax==24 && layout.enableAutoSizing, "unresolved prefab rect uses standard fit");
    layout = new TextMeshProUGUI { verticalAlignment=VerticalAlignmentOptions.Bottom };
    CaptionStyle.Apply(layout, rush.Label);
    Check(layout.margin.y>0 && layout.margin.w<0, "bottom aligned source");
    var signals=new List<int>();
    AppDomain.CurrentDomain.SetData("LumenTale.AniWikiFrames.Rendered.1",new Action<EvolutionSection,int>((panel, rank)=>signals.Add(rank)));
    Show("By Trait Use"); Show("???"); section.Container.activeSelf=false; Show("By Trait Use"); section.Container.activeSelf=true;
    Check(signals.SequenceEqual(new[]{2,1,0}),"real arrow hook informs test listener for changed, ordinary and locked panels");
    AppDomain.CurrentDomain.SetData("LumenTale.AniWikiFrames.Rendered.1",null);
    var published = new List<(int rank,TextMeshProUGUI? caption,string name)>();
    const string bus2="LumenTale.AniWikiFrames.Rendered.2";
    AppDomain.CurrentDomain.SetData(bus2,new Action<EvolutionSection,int,TextMeshProUGUI?,string>((panel,rank,t,name)=>published.Add((rank,t,name))));
    var label2 = Show("By Trait Use")[0];
    Show("???"); section.Container.activeSelf=false; Show("By Trait Use"); section.Container.activeSelf=true;
    Check(published.Count==3 && published[0].rank==2 && published[0].caption==label2 && published[0].name=="example/same name",
        "capture helper gets the actual changed TMP object");
    Check(published.Skip(1).All(p=>p.caption==null && p.name==""), "no masked captions or names shared");
    var middle = new FormData { PrivateName = true };
    var second = new EvolveByLevel { Level = 42 };
    middle.Evolutions = new() {second};
    var firstStep = new EvolveByLevel { Level = 32, EvolutionTarget = middle };
    form.Evolutions = new() { firstStep };
    var other = new FormData { PrivateName = true, Evolutions = new() { second } };
    var nextBodies = new RectTransform();
    var stageBodies = new RectTransform();
    var stage1=section.ArrowSection1;
    var stage2=section.ArrowSection2;
    (TextMeshProUGUI first,TextMeshProUGUI last) Chain(string left="By Level",string right="By Level",
                                                       FormData? onRight=null, bool hide=false)
    {
        published.Clear();
        section.Graph = top => {
            section.Draw = (a,b) => { a.Append().Label(left); b.Append(); };
            section.CreateEvolutionsForData(top,stage1,stageBodies);
            section.Draw = (a,b) => { a.Append().Label(right); b.Append(); };
            section.Placeholder.gameObject.activeSelf=hide;
            section.CreateEvolutionsForData(onRight??middle,stage2,nextBodies);
            section.Placeholder.gameObject.activeSelf=false;
        };
        section.BuildGraph(form);
        return (stage1.Children.Last().Captions.Single(),stage2.Children.Last().Captions.Single());
    }
    var both=Chain();
    Check(both.first.text=="Level 32" && both.last.text=="Level 42","Bonkey chart with unseen middle form");
    Check(published.Count==1 && published[0].rank==2 && published[0].caption==both.first,"one screenshot signal for the whole chart");
    Check(plugin.Log.Lines.Any(x=>x.Contains("step 2") && x.Contains("Level 42")), "log level grouped under known first form");
    Check(entries.SequenceEqual(initial) && !entries.Any(e=>e.AnimonFormGUID==middle._guid),"no new discovery or research");
    const string bus3="LumenTale.AniWikiFrames.Rendered.3";
    var groups = new List<(int rank,TextMeshProUGUI[] captions,string name)>();
    var census=GameMaster.FormDatabase;
    Coverage.Record();
    Check(census.ListReads==0,"no aggregate scan in regular game or with a legacy listener");
    const string summary="Rule coverage (types only) ";
    int Summaries()=>plugin.Log.Lines.Count(s=>s.StartsWith(summary));
    AppDomain.CurrentDomain.SetData(bus3,new Action<EvolutionSection,int,TextMeshProUGUI[],string>((p,r,c,n)=>groups.Add((r,c,n))));
    var live = Chain();
    Check(groups.Count==1 && groups[0].name=="example/same name" && groups[0].captions.SequenceEqual(new[]{live.first,live.last}),
        "one complete ordered Bonkey chart for the new recorder");
    Check(published.Count==0,"only one recorder notified with multiple listeners");
    Check(census.ListReads==1 && Summaries()==0,"empty early list does not publish fictional zero coverage");
    // Five versions of one parameterized rule, several distinct methods on
    // one form, a duplicate pointer and two malformed rows.
    var region = new FormData {PrivateName=true, Species="private-name"};
    for (int i=0;i<5;++i) region.Evolutions.Add(new EvolveByLevelWithParameters{Level=36,EvolveByArea=true});
    var privateTrait = new EvolveByTraitUsage { Fail=true };
    var mixedForm = new FormData {PrivateName=true, Evolutions=new(){privateTrait,new EvolveByLevelKinedge{Level=6}}};
    var unhandled = new FormData {PrivateName=true, Evolutions=new(){new EvolveChagmaLuck(),new EvolveByItemToypette()}};
    census.Loaded.AddRange(new[]{form,region,region,mixedForm,unhandled,new FormData(),new FormData{Evolutions=new(){null!}},null!});
    var originals=census.Loaded.ToArray();
    int lookups=census.Reads;
    live = Chain(right:"???");
    Check(groups.Count==2 && groups.Last().captions.SequenceEqual(new[]{live.first}), "masked second caption excluded");
    var report=plugin.Log.Lines.Single(s=>s.StartsWith(summary));
    Check(report.Contains("typesWithHandler=3/6 formsWithRules=4 allTypesHandled=2 mixed=1 unhandled=1") &&
        report.Contains("noRules=1 unreadable=2 duplicateRows=1"),"aggregate classifies complete, mixed, unknown and invalid forms");
    Check(report.Contains("Unsupported=2,Level=1,Parameters=1,Trait=1"),
        "a repeated form and five map variants still count as one source");
    Check(report.Contains("pendingByFamily=[R2=1,R3=1,R5=1]"),"pending methods get anonymous counts independent of primary type totals");
    Check(!report.Contains("_guid") && !report.Contains(region._guid) && !report.Contains("private-name") &&
        !report.Contains("Kinedge") && !report.Contains("Chagma") && !report.Contains("Toypette"),
        "no names, GUIDs or custom class names in coverage");
    Check(census.Loaded.SequenceEqual(originals) && privateTrait.Reads==0 && census.Reads==lookups &&
        entries.SequenceEqual(initial),"summary does not evaluate conditions, query targets or change any discovery");
    Chain(hide:true);
    Check(groups.Count==3 && groups.Last().captions.Length==1,"no caption from closed column");
    Check(census.ListReads==2 && Summaries()==1,"no extra scan on the next visit");
    Coverage.Reset();
    section.Container.activeSelf=false;
    Chain(hide:true);
    section.Container.activeSelf=true;
    Check(groups.Last().captions.Length==0 && groups.Last().name=="" && groups.Last().rank==0, "locked chart sends no details");
    Check(census.ListReads==2,"no coverage scan triggered by a locked chart");
    census.Fail=true;
    var intact=Chain();
    census.Fail=false;
    Check(intact.first.text=="Level 32" && intact.last.text=="Level 42" && groups.Last().captions.Length==2 &&
        plugin.Log.Lines.Contains(summary+"unavailable (InvalidOperationException)") &&
        !plugin.Log.Lines.Any(s=>s.Contains("private details")),"census failure preserves chart and recording, exception details withheld");
    Coverage.Reset();
    GameMaster._formDatabase=null;
    for (int i=0;i<5;++i) Coverage.Record();
    Check(census.ListReads==3 && plugin.Log.Lines.Count(s=>s==summary+"unavailable (no loaded list)")==1,
        "missing backing field stops retries and never triggers a database load");
    GameMaster._formDatabase=census;
    census.Loaded.Clear();
    Coverage.Reset();
    census.Loaded.Add(new FormData { PrivateName=true, Evolutions=new(){basic,time,item,trait,catches,defeat,new EvolveByCimitrickFusion()} });
    Coverage.Record();
    Check(plugin.Log.Lines.Any(s=>s.StartsWith(summary+"typesWithHandler=7/7 formsWithRules=1 allTypesHandled=1") &&
        s.Contains("Level=1,Parameters=1,Item=1,Trait=1,Catch=1,Defeat=1,Fusion=1")),
        "counts use the seven exact class handlers without depending on available instance fields");
    census.Loaded.Clear();
    // Reproduce the aggregate in the December test. The distribution
    // between the six pending types is synthetic, because it was not logged.
    Coverage.Reset();
    void AddSources(EvolutionMethod example,int count)
    {
        for(int i=0;i<count;++i) census.Loaded.Add(new FormData { PrivateName=true,Evolutions=new(){example} });
    }
    AddSources(basic,28); AddSources(time,10); AddSources(item,9); AddSources(trait,5);
    AddSources(catches,1); AddSources(defeat,1); AddSources(new EvolveByCimitrickFusion(),1);
    AddSources(new EvolveByLevelPinchop(),1); AddSources(new EvolveChagmaLuck(),1);
    AddSources(new EvolveByItemToypette(),3); AddSources(new EvolveByLevelMinube(),4);
    AddSources(new EvolveByLevelKinedge(),2); AddSources(new EvolveByLevelQuidvil(),2);
    for (int i=0;i<101;++i) census.Loaded.Add(new FormData{PrivateName=true});
    Coverage.Record();
    Check(plugin.Log.Lines.Any(s=>s.Contains("typesWithHandler=7/13 formsWithRules=68 allTypesHandled=55 mixed=0 unhandled=13 noRules=101") &&
        s.Contains("pendingByFamily=[R1=1,R2=1,R3=3,R4=4,R5=2,R6=2]")),
        "169-form simulated census reproduces measured total without leaking species names");
    census.Loaded.Clear();
    // The test report should identify the selected card, even when both
    // cards have the same evolution graph and the first arrow never changes.
    var selected=new FormData{ Species="Second", FormName="Base Form" };
    var unseenPage=new FormData{ PrivateName=true };
    entries.Add(new AniWikiEntry(selected._guid,true, KnowledgeLevel:2));
    section.KnowledgeLevelTarget=4;
    section.Graph = _ => {
        section.Draw = (a,b) => { a.Append().Label("By Level"); b.Append(); };
        section.CreateEvolutionsForData(form,stage1,stageBodies);
    };
    section.BuildGraph(selected);
    Check(groups.Last().name=="Second/Base Form" && groups.Last().captions.Single().text=="Level 32",
        "known selected form labels a screenshot of the whole chart, independently of first arrow");
    section.BuildGraph(form);
    Check(groups.Last().name=="example/same name","returning to first form refreshes the report name");
    section.BuildGraph(unseenPage);
    Check(groups.Last().name=="example/same name","no name read for unseen page");
    section.Placeholder.gameObject.activeSelf=true;
    section.BuildGraph(selected);
    section.BuildGraph(selected);
    Check(plugin.Log.Lines.Count(s=>s=="Chart state Second/Base Form | placeholder visible | knowledge=2 target=4")==1 &&
        groups.Last().rank==0 && groups.Last().name=="" && groups.Last().captions.Length==0,
        "placeholder reported once with actual game knowledge, no locked screenshot detail");
    section.Placeholder.gameObject.activeSelf=false;
    section.Container.activeSelf=false;
    section.BuildGraph(selected);
    Check(plugin.Log.Lines.Any(s=>s.StartsWith("Chart state Second/Base Form | container closed")),
        "closed container distinguished from placeholder");
    section.Container.activeSelf=true;
    section.Graph = _ => { };
    section.BuildGraph(selected);
    Check(plugin.Log.Lines.Any(s=>s.StartsWith("Chart state Second/Base Form | no arrows created")) &&
        groups.Last().rank==0 && groups.Last().name=="","empty page cancels pending capture with no details");
    int beforeUnknown=plugin.Log.Lines.Count;
    section.BuildGraph(unseenPage);
    Check(plugin.Log.Lines.Count==beforeUnknown,"unseen card adds no diagnostic");
    section.Graph = _ => {
        section.Draw = (a,b) => { a.Append().Label("???"); b.Append(); };
        section.CreateEvolutionsForData(form,stage1,stageBodies);
    };
    section.BuildGraph(selected);
    Check(plugin.Log.Lines.Any(s=>s.StartsWith("Chart state Second/Base Form | no eligible caption")) &&
        groups.Last().rank==1 && groups.Last().captions.Length==0, "no reveal on unrecognized arrow");
    Check(entries.Count==2 && entries[1].KnowledgeLevel==2 && section.KnowledgeLevelTarget==4,
        "report did not modify knowledge or the requirement");
    section.Graph = _ => {
        section.Draw = (a,b) => { a.Append().Label("By Level"); b.Append(); };
        section.CreateEvolutionsForData(form,stage1,stageBodies);
        section.Placeholder.gameObject.activeSelf=true;
    };
    section.BuildGraph(selected);
    Check(groups.Last().rank==0 && groups.Last().captions.Length==0 && groups.Last().name=="",
        "page masked at end of build cancels a previous caption in the same graph");
    section.Placeholder.gameObject.activeSelf=false;
    entries.RemoveAt(1);
    form.Evolutions = new(){basic,item};
    var split = Show("By Level", "Through Item");
    Check(groups.Last().captions.SequenceEqual(split), "multiple first-column branches in order");
    var friendId=Guid.NewGuid().ToString();
    GameMaster.MonsterDatabase[friendId]=new(friendId,"Seen friend","NAME_FRIEND");
    var specialFriend=new EvolveByLevelPinchop { Level=55, Animon=new(friendId) };
    var specialHits=new EvolveChagmaLuck { RequiredHitCount=7 };
    var rareCases = new (EvolutionMethod method,string label,string field)[]{
        (new EvolveByItemToypette{Level=16,Item=new(itemID),RequiredForms=new(){new(knownId),new(foe._guid)}},"Through Item","configuredLevel=16,forms=2,itemRef=True"),
        (new EvolveByLevelMinube{Level=19,RequiredForms=new(){new(knownId)}},"By Level +","configuredLevel=19,forms=1"),
        (new EvolveByLevelKinedge{Level=31},"By Level","configuredLevel=31"),
        (new EvolveByLevelQuidvil{Level=52},"Special","configuredLevel=52")
    };
    foreach(var (rule,originalText,detail) in rareCases)
    {
        form.Evolutions=new(){rule};
        Show("???");
        Check(groups.Last().captions.Length==0 && !plugin.Log.Lines.Any(s=>s.Contains(detail)),
            "rare probe ignores masked caption "+rule.GetType().Name);
        section.Placeholder.gameObject.activeSelf=true;
        Show(originalText);
        section.Placeholder.gameObject.activeSelf=false;
        Check(groups.Last().rank==0 && !plugin.Log.Lines.Any(s=>s.Contains(detail)),
            "rare probe respects game knowledge "+rule.GetType().Name);
        var untouched=Show(originalText)[0];
        Check(untouched.text==originalText && !untouched.enableAutoSizing && groups.Last().rank==2 &&
            groups.Last().captions.Single()==untouched && plugin.Log.Lines.Any(s=>s.Contains(detail)),
            "visible original caption captured without replacing "+rule.GetType().Name);
    }
    Check(!plugin.Log.Lines.Any(s=>s.Contains(knownId)||s.Contains(foe._guid)||s.Contains(itemID)),
        "rare probes never log raw form and item keys");
    form.Evolutions=new(){rareCases[0].method};
    Check(Show("By Level")[0].text=="By Level" && groups.Last().captions.Length==0,
        "wrong category cannot start an item probe");
    form.Evolutions=new(){new EvolveByLevelMinube{Level=21,EvolutionTarget=middle},
        new EvolveByLevelMinube{Level=35,EvolutionTarget=middle}};
    var rareChain=Chain(left:"By Level +");
    Check(rareChain.first.text=="By Level +" && rareChain.last.text=="By Level" &&
        groups.Last().captions.SequenceEqual(new[]{rareChain.first}),"ambiguous rare group does not reveal the next step");
    form.Evolutions=new(){specialFriend,specialHits};
    var specialLabels=Show("By Level +","Special");
    Check(groups.Last().captions.SequenceEqual(specialLabels) && groups.Last().rank==2 &&
          specialLabels.All(x=>!x.enableAutoSizing) && specialLabels[0].text=="By Level +" && specialLabels[1].text=="Special",
          "unverified special methods can be recorded without changing the game text");
    Check(plugin.Log.Lines.Any(x=>x.Contains("requiredHits=7,trackedFields=2")) &&
          plugin.Log.Lines.Any(x=>x.Contains("configuredLevel=55,partner=unknown")) && GameMaster.MonsterDatabase.Reads==0,
          "diagnose special methods without a lookup of unseen partners");
    entries.Add(new AniWikiEntry(Guid.NewGuid().ToString(),true,AnimonGUID:friendId));
    Show("???","???");
    Check(groups.Last().captions.Length==0 && GameMaster.MonsterDatabase.Reads==0,
        "no probe or screenshot details for hidden captions");
    Show("By Level +","Special");
    Check(GameMaster.MonsterDatabase.Reads==1 && plugin.Log.Lines.Any(x=>x.Contains("partner=Seen friend"))
          && !plugin.Log.Lines.Any(x=>x.Contains(friendId)), "known partner diagnostic scoped to screenshot mode, id excluded");
    form.Evolutions=new(){new EvolveByLevelPinchop { Level=55, Animon=new(friendId), EvolutionTarget=middle }};
    Check(Chain().last.text=="By Level","observed unchanged arrow cannot authorize hidden second step");
    // Invented species names. A list is shown only when every required
    // species is known and every ID resolves to an unambiguous display name.
    var friend2=Guid.NewGuid().ToString();
    var friend3=Guid.NewGuid().ToString();
    var monsters=GameMaster.MonsterDatabase;
    monsters[friend2]=new(friend2,"Flare","NAME_FLARE");
    monsters[friend3]=new(friend3,"Brook","NAME_BROOK");
    var recipe=new EvolveByCimitrickFusion { RequiredMaterials=new(){new(friendId),new(friend2)}, EvolutionTarget=middle };
    form.Evolutions=new(){recipe};
    string FusionLabel()=>Show("Special")[0].text;
    reads=monsters.Reads;
    var originalFusion=Show("Special")[0];
    Check(originalFusion.text=="Special" && !originalFusion.enableAutoSizing && monsters.Reads==reads &&
        groups.Last().rank==2 && groups.Last().captions.Single()==originalFusion,
        "partially undiscovered fusion: original Special is a capture anchor, no names fetched");
    Check(Chain(left:"Special").last.text=="By Level" && groups.Last().captions.Length==1,
        "unresolved fusion cannot authorize a hidden link");
    var unknownFormId=Guid.NewGuid().ToString();
    entries.Add(new AniWikiEntry(unknownFormId,false,AnimonGUID:friend2));
    Check(FusionLabel()=="Special" && monsters.Reads==reads,"empty knowledge entry is not a discovery");
    entries[2]=entries[2] with { SeenLost=true };
    section.Placeholder.gameObject.activeSelf=true;
    Check(FusionLabel()=="Special" && monsters.Reads==reads && groups.Last().rank==0 &&
        groups.Last().captions.Length==0,"locked Special requests no capture and no name lookup");
    section.Placeholder.gameObject.activeSelf=false;
    Check(Show("???")[0].text=="???" && groups.Last().rank==1 && groups.Last().captions.Length==0 &&
        Show("By Level")[0].text=="By Level" && monsters.Reads==reads,
        "masked and mismatched methods do not trigger a fusion lookup");
    Check(FusionLabel()=="Fuse with\nSeen friend\n+ Flare" && groups.Last().captions.Single().enableAutoSizing &&
        monsters.Reads==reads+2, "known species list uses the stored order and all required names");
    entries.Add(new AniWikiEntry(Guid.NewGuid().ToString(),false,Caught:true,AnimonGUID:friend3));
    recipe.RequiredMaterials.Add(new(friend3));
    Check(FusionLabel()=="Fuse with\nSeen friend\n+ Flare\n+ Brook","three known species fit four rows");
    recipe.RequiredMaterials.Reverse();
    Check(FusionLabel()=="Fuse with\nBrook\n+ Flare\n+ Seen friend","refresh reads the current recipe in order");
    reads=monsters.Reads;
    recipe.RequiredMaterials.Add(new(Guid.NewGuid().ToString()));
    Check(FusionLabel()=="Special" && monsters.Reads==reads,"overlong list is never truncated");
    recipe.RequiredMaterials.RemoveAt(3);
    recipe.RequiredMaterials[2]=new(Guid.Parse(friend2).ToString("N").ToUpperInvariant());
    Check(FusionLabel()=="Special" && monsters.Reads==reads,"duplicate species under a different GUID format rejected");
    recipe.RequiredMaterials[2]=new(Guid.Empty.ToString());
    Check(FusionLabel()=="Special" && monsters.Reads==reads,"empty ID invalidates all materials");
    recipe.RequiredMaterials[2]=null!;
    Check(FusionLabel()=="Special" && monsters.Reads==reads,"null material never produces a partial recipe");
    recipe.RequiredMaterials.Clear();
    Check(FusionLabel()=="Special" && monsters.Reads==reads,"empty recipe unchanged");
    recipe.RequiredMaterials=null;
    Check(FusionLabel()=="Special" && monsters.Reads==reads,"missing material list unchanged");
    recipe.RequiredMaterials=new(){new(friend2)};
    Check(FusionLabel()=="Fuse with\nFlare","one required material with no plus sign");
    monsters[friend2]=new(friend3,"Brook","NAME_BROOK");
    Check(FusionLabel()=="Special","database returned a different species");
    foreach(string invalid in new[]{ "NAME_FLARE", "???", "<b>Test", friend2, "Unknown blend", " Foo", "A+B", "KEY_NAME" })
    {
        monsters[friend2]=new(friend2,invalid,"NAME_FLARE");
        Check(FusionLabel()=="Special","invalid fusion material name stays private: "+invalid.Length);
    }
    monsters[friend2]=new(friend2,"brook","NAME_FLARE");
    recipe.RequiredMaterials.Add(new(friend3));
    Check(FusionLabel()=="Special","ambiguous translations do not merge two materials");
    monsters[friend2]=new(friend2,"Flare","NAME_FLARE");
    reads=monsters.Reads;
    form.Evolutions.Add(new EvolveByCimitrickDefeated { EvolutionTarget=middle });
    Check(FusionLabel()=="Special" && monsters.Reads==reads && groups.Last().rank==2,
        "unsupported same-target alternatives stay whole and are still recorded");
    Check(!plugin.Log.Lines.Any(line=>line.Contains(friend2) || line.Contains(friend3) || line.Contains(unknownFormId)),
        "no material identifiers in a report");
    entries.RemoveRange(2,2);
    form.Evolutions=new(){specialFriend};
    AppDomain.CurrentDomain.SetData(bus3,null);
    section.KnowledgeLevelTarget=28;
    section.Graph=null;
    section.BuildGraph(form);
    Check(!plugin.Log.Lines.Any(s=>s.Contains("target=28")), "no chart state reported outside the manager's test");
    reads=GameMaster.MonsterDatabase.Reads;
    Check(Show("By Level +")[0].text=="By Level +" && GameMaster.MonsterDatabase.Reads==reads,
        "special diagnostics inactive outside manager's frame test");
    form.Evolutions=new(){recipe};
    Check(FusionLabel()=="Special" && published.Last().rank==1 && published.Last().caption==null,
        "older capture protocol receives no Special anchor");
    recipe.RequiredMaterials=new(){new(friendId)};
    Check(FusionLabel()=="Fuse with\nSeen friend","fusion requirements work without the test helper");
    entries.RemoveAt(1);
    form.Evolutions = new(){firstStep};
    second.Level=51;
    Check(Chain(right:"By\nLevel").last.text=="Level 51","second level responds to live rule changes");
    Check(Chain(right:"???").last.text=="???","question mark on arrow unchanged");
    Check(Chain(right:"By Level +").last.text=="By Level +","plain level cannot replace a composite step");
    middle.Evolutions = new(){item};
    Player.Inventory=bag;
    Player.Party=new(){mine};
    reads=bag.Reads;
    Check(Chain(right:"Through Item").last.text==plainItem && bag.Reads==reads,
        "hidden second step cannot borrow inventory status from active first form");
    middle.PrivateName=false;
    entries.Add(new AniWikiEntry(middle._guid,true,true));
    Check(Chain(right:"Through Item").last.text==plainItem && bag.Reads==reads,
        "known second step requires its own party match");
    Player.Party.Add(new Animon{formData=middle});
    Check(Chain(right:"Through Item").last.text==plainItem+"\nIn bag: 7",
        "known second step matches its own party member");
    Player.Party.RemoveAt(1);
    Check(Chain(right:"Through Item").last.text==plainItem,"second-step status removed on party change");
    entries.RemoveAt(1);
    middle.PrivateName=true;
    Player.Party=null;
    reads=bag.Reads;
    Check(Chain(right:"By Level").last.text=="By Level" && Chain(right:"???").last.text=="???" && bag.Reads==reads,
        "hidden/mismatched linked item never reads the bag");
    Check(Chain(left:"???",right:"Through Item").last.text=="Through Item" && bag.Reads==reads,
        "an unlinked item stays unchanged");
    Player.Inventory=null;
    middle.Evolutions = new(){new EvolveByLevelWithParameters { Level=28, EvolveByNight=true }};
    Check(Chain(right:"By Level +").last.text=="Level 28\n+ Night","explicit linked conditional level");
    Check(Chain(right:"By Level").last.text=="By Level","not enough evidence for the conditional step");
    middle.Evolutions = new(){trait};
    reads=trait.Reads;
    Check(Chain(right:"By Trait Use").last.text=="Trait\n20 uses" && trait.Reads==reads,
        "linked trait count without reading private emotion or party");
    middle.Evolutions = new(){catches};
    Check(Chain(right:"Special").last.text=="Special","generic special caption insufficient for private form");
    middle.Evolutions = new(){new EvolveByItemToypette { Level=9, Item=item.Item }};
    Check(Chain(right:"Through Item").last.text=="Through Item","linked custom item needs its own supported rule");
    middle.Evolutions = new(){second};
    Check(Chain(left:"???").last.text=="By Level","first step must have a recognized label");
    Check(Chain(onRight:other).last.text=="By Level","unrelated unseen form not matched by shared names");
    Check(Chain(hide:true).last.text=="By Level" && published.Count==1 && published[0].rank==2,"closed step preserves first anchor");
    section.Container.activeSelf=false;
    var protectedPage=Chain();
    Check(protectedPage.first.text=="By Level" && protectedPage.last.text=="By Level" && published.Single().rank==0, "locked chart stays hidden");
    section.Container.activeSelf=true;
    middle.Evolutions.Add(new EvolveByLevelKinedge { Level=55, EvolutionTarget=second.EvolutionTarget });
    Check(Chain().last.text=="By Level","do not simplify specialized alternatives");
    middle.Evolutions.RemoveAt(1);
    second.Level=0;
    Check(Chain().last.text=="By Level","unknown level leaves original label");
    second.Level=44;
    Check(Chain().last.text=="Level 44","revisit reuses neither old text nor old level");
    section.CreateEvolutionsForData(middle,stage2,nextBodies);
    Check(stage2.Children.Last().Captions.Single().text=="By Level","a previous chart never authorizes a new link");
    section.Graph = top => section.CreateEvolutionsForData(middle,stage2,nextBodies);
    section.BuildGraph(form);
    Check(stage2.Children.Last().Captions.Single().text=="By Level","no cross-page linkage");
    section.Graph=null;
    AppDomain.CurrentDomain.SetData(bus2,null);
    int beforeNormal=plugin.Log.Lines.Count;
    form.Evolutions=new(){new EvolveByLevel{Level=67}};
    Check(Show("By Level")[0].text=="Level 67" && plugin.Log.Lines.Count==beforeNormal,
        "normal play retains exact captions and skips detailed logs after the listener leaves");
    form.Evolutions = new() { item };
    GameMaster.ItemDatabase.Clear();
    Check(Show("Through Item")[0].text == "Through Item", "unknown item");
    GameMaster.ItemDatabase.Add(itemID, new("key", "<size=99>Bad", "", itemID));
    Check(Show("Through Item")[0].text == "Through Item", "invalid lookup result");
    Check(entries.SequenceEqual(initial), "entry values unchanged");
    Check(plugin.Log.Lines.Where(m => m.Contains("Exception")).OrderBy(m=>m).SequenceEqual(new[]{
        "Progress omitted: bag read InvalidOperationException.",
        "Progress omitted: trait read InvalidOperationException.",
        summary+"unavailable (InvalidOperationException)"}), "only deliberate inventory, counter and summary read failures");
    Check(Player.StorageReads==0 && Animon.LevelReads==0,"no storage or personal level reads throughout all scenes");
    plugin.Unload();
    form.Evolutions = new() { basic };
    Check(Show("By Level")[0].text == "By Level", "Harmony hook removed");
    Console.WriteLine($"{passed} checks passed with a managed UI fixture.");
}
catch
{
    foreach (var line in plugin.Log.Lines) Console.Error.WriteLine(line);
    throw;
}
