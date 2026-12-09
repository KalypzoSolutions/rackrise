namespace RackRise.Sim.Customers;

/// <summary>
/// Namen und Mail-Vorlagen für zufällige Anfragen (docs/features/customers/design.md, Regel 13). Alles fiktiv (D-003).
/// {needs} und {price} werden ersetzt.
/// </summary>
public static class CustomerPool
{
    private static readonly Dictionary<string, (string[] Names, string[] Messages)> ByProduct = new()
    {
        [Product.MiniVps.Name] = (
            ["Jonas (Azubi Fachinformatik)", "Mia (Bloggerin in spe)", "Paul (Hobby-Bastler)", "Sophie (Informatik, 3. Semester)", "Kevin (weiß, was ein Server ist)", "Ayşe (Bot-Entwicklerin)", "Tim (\"nur mal ausprobieren\")"],
            [
                "Moin! Ich brauch was Kleines für meinen Discord-Bot. Der Laptop meiner Mutter will ihn nicht mehr hosten.",
                "Hey, kannst du mir nen kleinen Server geben? Es geht um ein Uni-Projekt, Abgabe ist … sagen wir bald.",
                "Hallo, ich hätte gern einen VPS. Ich weiß noch nicht wofür, aber ich will einen haben.",
                "Servus! Mein Raspberry Pi ist beim Umzug in die Spülmaschine gefallen. Lange Geschichte. Brauche Ersatz.",
                "Hi, ich will Linux lernen und hab gehört, man braucht dafür einen eigenen Server. Stimmt das? Egal, ich nehm einen.",
            ]),
        [Product.Webhosting.Name] = (
            ["Kleingartenverein Grüne Daumen e. V.", "Bäckerei Krümel", "Tanzschule Wackelbein", "Imkerin Gerda", "Skatclub Herz Dame", "Pfadfinder Stamm Igel"],
            [
                "Sehr geehrte Damen und Herren, unsere Homepage liegt seit 2009 bei einem Anbieter, den es nicht mehr gibt. Sie geht trotzdem noch. Wir haben Angst.",
                "Hallo! Wir brauchen eine Webseite mit unseren Öffnungszeiten. Mehr nicht. Wirklich. Höchstens noch ein Gästebuch.",
                "Unser Neffe hat die Seite gebaut, jetzt studiert er in Australien. Können Sie die übernehmen? Er sagt, es ist „nur nginx und mariadb“.",
                "Liebe Garage, wir suchen ein Zuhause für unseren Blog. Bitte gut behandeln, er ist empfindlich.",
                "Moin, wir wollen online gehen. Mein Mann sagt, das Internet ist eine Modeerscheinung. Ich sage: Er irrt.",
            ]),
        [Product.GameServer.Name] = (
            ["xX_Klötzchen_Xx", "Gilde der Blockbauer", "Discord „Freitagabend-Chaos“", "Lukas (13, Taschengeld gespart)", "Clan Spitzhacke", "Die Creeper-Crew"],
            [
                "yo, brauchen nen minecraft server für unseren clan. muss laggfrei sein sonst gibts stress im discord",
                "Hallo, wir sind 12 Leute und bauen seit drei Jahren an einer Burg. Unser alter Host hat aufgegeben. Bitte rette die Burg.",
                "Wir brauchen nen Server, auf dem der Creeper nicht wieder alles sprengt. Kannst du da was machen? Also technisch?",
                "Freitag ist Zocken-Abend. Bis Freitag muss das laufen. Heute ist Donnerstag. Kein Druck.",
                "Ich hab meiner Mama gesagt, das ist für die Schule. Ist es auch irgendwie. Wir bauen das Rathaus nach.",
            ]),
        [Product.CompanyVps.Name] = (
            ["Steuerbüro Zahlenfreund", "Fahrschule Kupplung & Söhne", "Zahnarztpraxis Dr. Bohr", "Hausverwaltung Treppenhaus GmbH", "Startup „Blockchain für Brötchen“"],
            [
                "Sehr geehrte Damen und Herren, wir benötigen einen zuverlässigen Server für unsere Praxissoftware. Zuverlässig ist dabei das wichtigste Wort.",
                "Guten Tag, unser IT-Mensch ist in Rente gegangen und hat nur einen Zettel hinterlassen: „Nicht den grauen Kasten ausschalten.“ Wir hätten gern einen neuen grauen Kasten.",
                "Hallo, wir sind ein junges Startup und disruptieren gerade den Bäckereimarkt. Dafür brauchen wir Cloud. Sie sind doch Cloud?",
                "Wir haben gehört, Sie sind günstig und freundlich. Bitte bleiben Sie auch zuverlässig, dann werden wir gute Freunde.",
                "Unser Server steht in der Teeküche und wird jeden Morgen von der Kaffeemaschine ausgeknipst. Wir möchten umziehen.",
            ]),
        [Product.DedicatedServer.Name] = (
            ["Ingenieurbüro Statik & Söhne", "Agentur Pixelpracht", "Forschungsgruppe Schimmelpilz (Uni)", "Online-Shop Socken24", "Podcast „Drei Nerds, ein Mikro“"],
            [
                "Wir brauchen einen ganzen Server für uns allein. Teilen haben wir im Kindergarten gelernt und wieder verlernt.",
                "Hallo, unsere Berechnungen sind geheim und sehr groß. Bitte keine Nachbarn auf dem Server, die sind immer so neugierig.",
                "Wir rendern Videos. Viele Videos. Bitte geben Sie uns die stärkste Kiste, die Sie haben, und schauen Sie nicht so.",
                "Unser Shop hat am Black Friday drei Server angezündet. Bildlich gesprochen. Wir hätten gern einen, der das aushält.",
                "Wir möchten einen dedizierten Server. Was das genau ist, erklärt uns bestimmt Ihr Angebot.",
            ]),
        [Product.CompanyCluster.Name] = (
            ["Versandhaus Paketwunder AG", "Stadtwerke Kleinkleckersdorf", "Versicherung Sicher & Sorglos", "Logistik Kistenschieber GmbH", "Reisebüro Fernweh KG"],
            [
                "Sehr geehrte Damen und Herren, wir suchen einen Partner für drei Server. Unser letzter Partner war ein Hamster im Laufrad. Er hat gekündigt.",
                "Unser Vorstand hat beschlossen, dass wir eine Cloud brauchen. Unser Praktikant hat Sie gefunden. Bitte enttäuschen Sie den Praktikanten nicht.",
                "Wir brauchen drei Server, die niemals ausfallen. Niemals. Auch nicht am Wochenende. Besonders nicht am Wochenende.",
                "Hochverfügbarkeit ist uns wichtig. Was das genau heißt, weiß bei uns keiner, aber es steht im Vertrag.",
                "Wir haben gehört, in Garagen sind schon große Firmen entstanden. Wir wollen dabei sein, wenn es wieder passiert.",
            ]),
    };

    public static string RandomName(Product product, GameRandom random) => random.Pick(ByProduct[product.Name].Names);

    public static string RandomMessage(Product product, GameRandom random) => random.Pick(ByProduct[product.Name].Messages);

    public static readonly string[] Complaints =
    [
        "Das Internet ist kaputt! Also, mein Server. Also, beides irgendwie.",
        "Hallo?? Mein Dienst ist weg. Ich hab schon dreimal F5 gedrückt.",
        "Ich will mich ja nicht beschweren, aber: Ich beschwere mich hiermit.",
        "Seit Stunden nichts. Haben Sie es schon mit Aus- und Einschalten versucht? Ich schon. Bei mir. Hat nichts gebracht.",
        "Ist das so ein Wartungsfenster? Wenn ja, ist es sehr groß und ich sehe nicht hindurch.",
    ];

    public static readonly string[] ThankYous =
    [
        "Läuft wieder! Danke! Ich hab dir einen Keks in Gedanken geschickt.",
        "Alles wieder da. Ich nehme alles zurück, was ich in den letzten Stunden über dich gesagt habe.",
        "Perfekt, danke! Was war es denn? Nein, sag nichts. Es war DNS, oder?",
    ];
}
