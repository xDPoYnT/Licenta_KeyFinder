using KeyFinder.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KeyFinder.Web.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Game>         Games          => Set<Game>();
    public DbSet<Store>        Stores         => Set<Store>();
    public DbSet<PriceRecord>  PriceRecords   => Set<PriceRecord>();
    public DbSet<WishlistItem> WishlistItems  => Set<WishlistItem>();
    public DbSet<UserActivity> UserActivities => Set<UserActivity>();
    public DbSet<PriceHistory> PriceHistories => Set<PriceHistory>();
    public DbSet<GenreCategory>     GenreCategories     => Set<GenreCategory>();
    public DbSet<PlatformCategory> PlatformCategories => Set<PlatformCategory>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Game>(e => e.HasIndex(x => x.Title));
        b.Entity<Store>(e => e.HasIndex(x => x.StoreName).IsUnique());

        b.Entity<PriceRecord>(e =>
        {
            e.HasIndex(x => new { x.GameId, x.StoreId }).IsUnique();
            e.HasOne(x => x.Game).WithMany(g => g.PriceRecords).HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Store).WithMany(s => s.PriceRecords).HasForeignKey(x => x.StoreId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<WishlistItem>(e =>
        {
            e.HasIndex(x => new { x.UserId, x.GameId }).IsUnique();
            e.HasOne(x => x.User).WithMany(u => u.WishlistItems).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Game).WithMany().HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<UserActivity>(e =>
        {
            e.HasOne(x => x.User).WithMany(u => u.Activities).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Game).WithMany().HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Store).WithMany().HasForeignKey(x => x.StoreId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<PriceHistory>(e =>
        {
            e.HasIndex(x => new { x.GameId, x.StoreId, x.RecordedAt });
            e.HasOne(x => x.Game).WithMany().HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Store).WithMany().HasForeignKey(x => x.StoreId).OnDelete(DeleteBehavior.Cascade);
        });

        SeedData(b);
    }

    private static void SeedData(ModelBuilder b)
    {
        // ── Stores (7) ────────────────────────────────────────────────────────
        b.Entity<Store>().HasData(
            new Store { Id = 1, StoreName = "Steam",   BaseUrl = "https://store.steampowered.com", LogoEmoji = "🎮" },
            new Store { Id = 2, StoreName = "Kinguin", BaseUrl = "https://www.kinguin.net",        LogoEmoji = "👑" },
            new Store { Id = 3, StoreName = "CDKeys",  BaseUrl = "https://www.cdkeys.com",         LogoEmoji = "🔑" },
            new Store { Id = 4, StoreName = "GOG",     BaseUrl = "https://www.gog.com",            LogoEmoji = "🌐" },
            new Store { Id = 5, StoreName = "Eneba",   BaseUrl = "https://www.eneba.com",          LogoEmoji = "🟠" },
            new Store { Id = 6, StoreName = "G2A",     BaseUrl = "https://www.g2a.com",            LogoEmoji = "🟢" },
            new Store { Id = 7, StoreName = "Gamivo",  BaseUrl = "https://www.gamivo.com",         LogoEmoji = "🔵" },
            new Store { Id = 8, StoreName = "HRK Game",BaseUrl = "https://www.hrkgame.com",        LogoEmoji = "🟡" }
        );

        // ── Games (40) ────────────────────────────────────────────────────────
        b.Entity<Game>().HasData(
            new Game { Id=1,  Platforms="PC / PS5 / Xbox Series X", Title="The Witcher 3: Wild Hunt",      Genre="RPG", Tags="RPG, Open World, Fantasy, Dark Fantasy, Story Rich, Third Person", Developer="CD PROJEKT RED", Publisher="CD PROJEKT", KeyType="Steam Key / GOG Key",              EstimatedGameplayHours=100, IsFreeToPlay=false, MetacriticScore=92, Description="Ești Geralt din Rivia, un vânător de monștri în căutarea fiicei sale adoptive, Ciri, urmărită de o forță misterioasă numită Vânătoarea Sălbatică. Explorează o lume deschisă vastă, plină de orașe medievale, sate ruinate de război și păduri periculoase. Cu peste 250 de premii 'Jocul Anului', Witcher 3 îmbină o poveste profundă cu un sistem de luptă dinamic și consecințe morale care îți influențează finalul.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/292030/header.jpg"  },
            new Game { Id=2,  Platforms="PC / PS5 / Xbox Series X", Title="Cyberpunk 2077",                Genre="RPG", Tags="RPG, Open World, Cyberpunk, Action, Sci-Fi, Story Rich, First Person", Developer="CD PROJEKT RED", Publisher="CD PROJEKT", KeyType="Steam Key",              EstimatedGameplayHours=70,  IsFreeToPlay=false, MetacriticScore=86, Description="Cyberpunk 2077 este un RPG de acțiune în lume deschisă, plasat în Night City — un megalopolis obsedat de putere, glam și modificări corporale. Joci ca V, un mercenar care urmărește un implant unic ce oferă nemurire. Cu o narațiune ramificată, zeci de misiuni secundare complexe și un univers vizual copleșitor construit de CD PROJEKT RED, Night City îți oferă libertatea totală de a-ți construi propriul destin.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/1091500/header.jpg" },
            new Game { Id=3,  Platforms="PC", Title="Dota 2",                        Genre="Strategy", Tags="MOBA, Strategy, Free to Play, Competitive, Multiplayer, eSports", Developer="Valve", Publisher="Valve", KeyType="Free to Play",         EstimatedGameplayHours=500, IsFreeToPlay=true,  MetacriticScore=90, Description="În fiecare partidă de Dota 2, două echipe de câte 5 jucători se luptă pentru a distruge baza adversarului — 'Trona antică'. Din peste 120 de eroi disponibili, fiecare cu abilități unice, fiecare meci este diferit. Gratuit la bază, Dota 2 este unul dintre cele mai competitive și complexe MOBA-uri din lume, cu o comunitate de milioane de jucători și un circuit profesionist cu premii de zeci de milioane de dolari.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/570/header.jpg"    },
            new Game { Id=4,  Platforms="PC / PS4 / PS5 / Xbox One / Xbox Series X", Title="Elden Ring",                    Genre="Action RPG", Tags="Action RPG, Soulslike, Open World, Dark Fantasy, Difficult, Lore Rich", Developer="FromSoftware", Publisher="Bandai Namco", KeyType="Steam Key",       EstimatedGameplayHours=80,  IsFreeToPlay=false, MetacriticScore=96, Description="Creat de FromSoftware în colaborare cu romancierul George R.R. Martin, Elden Ring este un RPG de acțiune în lume deschisă plasat în Lands Between. Ca un Tarnished fără grație, pornești să reconstitui Elden Ring și să devii Elden Lord. Explorează câmpuri vaste, castele labirintice și dungeons ascunse, înfruntând boss-uri legendare într-un univers mitologic sumbru și magnific.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/1245620/header.jpg" },
            new Game { Id=5,  Platforms="PC / PS5", Title="Baldur's Gate 3",               Genre="RPG", Tags="RPG, Turn-Based, D&D, Fantasy, Co-op, Story Rich, Party Based", Developer="Larian Studios", Publisher="Larian Studios", KeyType="Steam Key / GOG Key",              EstimatedGameplayHours=120, IsFreeToPlay=false, MetacriticScore=96, Description="Strânge-ți grupul de aventurieri și pornește în aventura de o viață. Infectat de un parazit mindflayer, ești aruncat într-o lume de întuneric și haos — Faerûn, universul Dungeons & Dragons. Baldur's Gate 3 oferă libertate narativă fără precedent: fiecare decizie contează, fiecare personaj are o poveste proprie, iar lumea reacționează la alegerile tale. Joacă solo sau co-op cu până la 3 prieteni.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/1086940/header.jpg" },
            new Game { Id=6,  Platforms="PC / PS4 / Xbox One / Nintendo Switch", Title="Stardew Valley",                Genre="Simulation", Tags="Farming Sim, Indie, Relaxing, RPG, Multiplayer, Pixel Art, Life Sim", Developer="ConcernedApe", Publisher="ConcernedApe", KeyType="Steam Key",       EstimatedGameplayHours=60,  IsFreeToPlay=false, MetacriticScore=89, Description="Moștenești ferma bunicului tău și pleci din orașul aglomerat spre o viață liniștită în Stardew Valley. Cultivă legume, crește animale, minează în caverne periculate, pescuiește și construiește relații cu locuitorii din Pelican Town. Creat în întregime de un singur dezvoltator, Stardew Valley este una dintre cele mai dragi și mai complete experiențe indie din gaming.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/413150/header.jpg"  },
            new Game { Id=7,  Platforms="PC / PS4 / Xbox One / Nintendo Switch", Title="Hollow Knight",                 Genre="Metroidvania", Tags="Metroidvania, Indie, Platformer, Difficult, Dark, Atmospheric, Hand-Drawn", Developer="Team Cherry", Publisher="Team Cherry", KeyType="Steam Key",     EstimatedGameplayHours=40,  IsFreeToPlay=false, MetacriticScore=87, Description="Aventurează-te în adâncurile regatului uitat Hallownest — un vast imperiu de insecte ascuns sub pământ. Ca un mic cavaler mut, explorezi tunele întunecate, înfrunți creaturi corupte și dezlegi misterele unui regat prăbușit. Cu o artă hand-drawn splendidă, un soundtrack memorabil și un gameplay precis și profund, Hollow Knight este considerat unul dintre cele mai bune metroidvania-uri create vreodată.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/367520/header.jpg"  },
            new Game { Id=8,  Platforms="PC", Title="Counter-Strike 2",              Genre="FPS", Tags="FPS, Tactical, Competitive, Multiplayer, Free to Play, eSports", Developer="Valve", Publisher="Valve", KeyType="Free to Play",              EstimatedGameplayHours=300, IsFreeToPlay=true,  MetacriticScore=81, Description="Counter-Strike 2 este cel mai avansat Counter-Strike lansat vreodată. Construit pe motorul Source 2, CS2 aduce fum volumetric reactiv, un sistem de sub-tick care îmbunătățește înregistrarea loviturilor și grafice complet remodelate. Gratuit la bază, CS2 păstrează gameplay-ul tactic și competitiv iconic care a definit genul FPS timp de 25 de ani.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/730/header.jpg"    },
            new Game { Id=9,  Platforms="PC / PS4 / Xbox One", Title="Red Dead Redemption 2",         Genre="Action Adventure", Tags="Open World, Western, Action, Story Rich, Third Person, Realistic, Rockstar", Developer="Rockstar Games", Publisher="Rockstar Games", KeyType="Rockstar Key", EstimatedGameplayHours=90,  IsFreeToPlay=false, MetacriticScore=93, Description="America, 1899. Era Vestului Sălbatic se stinge. Arthur Morgan și banda Van der Linde se află în fugă după un jaf eșuat în Blackwater. Traversând munți înzăpeziți, mlăștini și orașe prospere, supraviețuiești, jefuiești și lupți pentru a-ți păstra banda unită. Rockstar Games a creat o capodoperă cinematografică cu una dintre cele mai bogate lumi deschise și cele mai profunde povești din istoria jocurilor video.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/1174180/header.jpg" },
            new Game { Id=10, Platforms="PC / PS4 / PS5 / Xbox One / Nintendo Switch", Title="Hades",                         Genre="Roguelite", Tags="Roguelite, Action, Greek Mythology, Indie, Story Rich, Fast-Paced", Developer="Supergiant Games", Publisher="Supergiant Games", KeyType="Steam Key",        EstimatedGameplayHours=55,  IsFreeToPlay=false, MetacriticScore=93, Description="Joci ca Zagreus, fiul nemuritor al lui Hades, care încearcă să fugă din Lumea Subterână. La fiecare tentativă, primești ajutorul zeilor olimpieni — Zeus, Athena, Poseidon și alții — care îți conferă puteri divine unice. Combinând un sistem de luptă fluid cu o narațiune care avansează indiferent dacă câștigi sau pierzi, Hades a redefinit genul roguelite.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/1145360/header.jpg" },
            new Game { Id=11, Platforms="PC / PS4 / Xbox One / Nintendo Switch", Title="Terraria",                      Genre="Sandbox", Tags="Sandbox, Pixel Art, 2D, Crafting, Exploration, Multiplayer, Boss Rush", Developer="Re-Logic", Publisher="Re-Logic", KeyType="Steam Key",          EstimatedGameplayHours=80,  IsFreeToPlay=false, MetacriticScore=83, Description="Sapă, construiește și luptă în lumea 2D generată procedural a Terraria. Explorează peșteri adânci, birocrați plutitoare și dimensiuni corupte în căutarea a sute de tipuri de obiecte și arme. Înfruntă 30+ boss-uri, construiește baze elaborate și joacă online cu prietenii. Cu actualizări gratuite timp de 13+ ani, Terraria este cel mai bun raport calitate-preț din gaming.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/105600/header.jpg"  },
            new Game { Id=12, Platforms="PC / Xbox One / PS4", Title="Path of Exile",                 Genre="ARPG", Tags="ARPG, Dark Fantasy, Hack and Slash, Free to Play, Loot, Complex", Developer="Grinding Gear Games", Publisher="Grinding Gear Games", KeyType="Free to Play",             EstimatedGameplayHours=400, IsFreeToPlay=true,  MetacriticScore=85, Description="Exilat pe continentul sălbatic Wraeclast, lupți pentru supraviețuire în acest ARPG dark fantasy gratuit. Path of Exile oferă cel mai complex sistem de personalizare din gen — un arbore de pasive cu peste 1.500 de noduri, sute de tipuri de obiecte și un sistem de crafting de neegalat. Fiecare ligă nouă (la fiecare 3 luni) reinventează complet meta-ul.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/238960/header.jpg"  },
            new Game { Id=13, Platforms="PC / PS4 / Xbox One", Title="Dark Souls III",                Genre="Action RPG", Tags="Soulslike, Action RPG, Dark Fantasy, Difficult, Atmospheric, Third Person", Developer="FromSoftware", Publisher="Bandai Namco", KeyType="Steam Key",       EstimatedGameplayHours=60,  IsFreeToPlay=false, MetacriticScore=89, Description="Focul se stinge pentru ultima oară și Lordul Cenușii a eșuat. Ca un Undead, călătorești prin Lothric — un regat aflat la capătul existenței — pentru a aprinde din nou flacăra sau a o lăsa să se stingă. Dark Souls III perfecționează formula FromSoftware cu cel mai fluid combat din serie, boss-uri de legendă și un design al nivelurilor magistral care te recompensează pentru fiecare secret descoperit.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/374320/header.jpg"  },
            new Game { Id=14, Platforms="PC / PS4 / PS5", Title="God of War",                    Genre="Action Adventure", Tags="Action Adventure, Norse Mythology, Story Rich, Third Person, Cinematic, Sony", Developer="Santa Monica Studio", Publisher="Sony Interactive Entertainment", KeyType="Steam Key", EstimatedGameplayHours=30,  IsFreeToPlay=false, MetacriticScore=94, Description="Kratos, fostul zeu al războiului, trăiește acum în tărâmurile nordice cu fiul său Atreus. Când soția sa moare, cei doi pornesc într-o călătorie pentru a-i împrăștia cenușa din vârful celei mai înalte munți din Cele Nouă Tărâmuri. Filmat într-un singur cadru neîntrerupt, God of War îmbină acțiunea viscerală cu o poveste emoționantă despre paternitate, pierdere și răscumpărare.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/1593500/header.jpg" },
            new Game { Id=15, Platforms="PC", Title="Portal 2",                      Genre="Puzzle", Tags="Puzzle, Sci-Fi, Co-op, Comedy, First Person, Singleplayer, Valve", Developer="Valve", Publisher="Valve", KeyType="Steam Key",           EstimatedGameplayHours=9,   IsFreeToPlay=false, MetacriticScore=95, Description="Portal 2 continuă povestea lui Chell, care se trezește în Aperture Science Laboratories controlate de AI-ul GLaDOS, după mulți ani de somn. Folosind pistolul cu portaluri pentru a traversa camere-puzzle ingenioase, descoperi secretele întunecate ale laboratorului. Modul co-op adaugă doi roboți, Atlas și P-Body, care trebuie să colaboreze pentru a rezolva puzzle-uri imposibile.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/620/header.jpg"    },
            new Game { Id=16, Platforms="PC / Xbox / Nintendo Switch", Title="Minecraft",                     Edition="Java & Bedrock Edition", Genre="Sandbox", Tags="Sandbox, Crafting, Survival, Multiplayer, Pixel Art, Building, Mojang", Developer="Mojang Studios", Publisher="Xbox Game Studios", KeyType="Microsoft/Mojang Key",          EstimatedGameplayHours=200, IsFreeToPlay=false, MetacriticScore=93, Description="Pachetul Java + Bedrock include ambele versiuni ale Minecraft. Java Edition e varianta originală PC cu suport complet pentru moduri și servere custom. Bedrock Edition permite cross-play cu jucătorii de pe console (Xbox, PlayStation, Nintendo Switch) și mobil. Construiești orice îți imaginezi, supraviețuiești nopților de zombi și explorezi dimensiuni ca Nether și End.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/1672970/header.jpg" },
            new Game { Id=17, Platforms="PC / PS4 / Xbox One", Title="Sekiro: Shadows Die Twice",     Genre="Action RPG", Tags="Soulslike, Samurai, Action RPG, Difficult, Japan, Third Person, Stealth", Developer="FromSoftware", Publisher="Activision", KeyType="Steam Key",       EstimatedGameplayHours=45,  IsFreeToPlay=false, MetacriticScore=90, Description="Ești Wolf, un shinobi de elită în Japonia feudală a secolului XVI, dedicat salvării stăpânului tău din mâinile unui clan rival. Spre deosebire de alte jocuri FromSoftware, Sekiro se concentrează pe deflecții precise și posture breaking în loc de stamina management. Un sistem de luptă revoluționar, o atmosferă japonistă autentică și boss-uri memorabile definesc această capodoperă.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/814380/header.jpg"  },
            new Game { Id=18, Platforms="PC / PS4 / PS5 / Xbox One / Xbox Series X", Title="Mass Effect Legendary Edition", Genre="RPG", Tags="RPG, Sci-Fi, Space, Story Rich, Third Person, Shooter, BioWare", Developer="BioWare", Publisher="Electronic Arts", KeyType="Steam Key / EA App Key",              EstimatedGameplayHours=120, IsFreeToPlay=false, MetacriticScore=89, Description="Mass Effect Legendary Edition reunește Mass Effect 1, 2 și 3 — plus toate DLC-urile lor — remasterizate pentru PC și console moderne. Ca Comandantul Shepard, conduci o echipă multispecie într-o aventură galactică pentru a salva civilizația de Reapers — rase mecanice antice care elimină periodic viața din galaxie. Alegerile tale din primul joc se propagă prin toată trilogia.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/1328670/header.jpg" },
            new Game { Id=19, Platforms="PC / PS4 / PS5 / Xbox One / Xbox Series X", Title="Grand Theft Auto V",            Edition="Premium Edition",        Genre="Action Adventure", Tags="Open World, Action, Crime, Multiplayer, Rockstar, GTA Online, Third Person", Developer="Rockstar North", Publisher="Rockstar Games", KeyType="Steam Key / Rockstar Key", EstimatedGameplayHours=80,  IsFreeToPlay=false, MetacriticScore=97, Description="GTA V Premium Edition include jocul de bază plus Criminal Enterprise Starter Pack pentru GTA Online — cel mai bun punct de intrare în multiplayer. Trei protagoniști: Michael, Trevor și Franklin, o lume deschisă colosală bazată pe Los Angeles și GTA Online cu actualizări continue și zeci de jucători simultan.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/271590/header.jpg"  },
            new Game { Id=20, Platforms="PC / Xbox One / Xbox Series X / Nintendo Switch", Title="Ori and the Will of the Wisps", Genre="Metroidvania", Tags="Metroidvania, Platformer, Beautiful, Atmospheric, Indie, Emotional, Music", Developer="Moon Studios", Publisher="Xbox Game Studios", KeyType="Steam Key / Xbox Key",     EstimatedGameplayHours=15,  IsFreeToPlay=false, MetacriticScore=90, Description="Ori pleacă într-o nouă aventură pentru a salva prietenul său Ku, o bufniță care și-a pierdut capacitatea de zbor. Explorând pădurea Niwen, descoperi o lume superbă plină de creaturi misterioase și pericole ascunse. Cu o artă vizuală de o frumusețe rară, un soundtrack orchestral emoționant de Gareth Coker și un gameplay platformer perfect, Ori and the Will of the Wisps este una din cele mai frumoase experiențe din gaming.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/1057090/header.jpg" },
            new Game { Id=21, Platforms="PC / Xbox One / Xbox Series X", Title="Deep Rock Galactic",            Genre="Shooter", Tags="Co-op, Shooter, Space, Dwarves, Procedural, Mining, Multiplayer", Developer="Ghost Ship Games", Publisher="Coffee Stain Publishing", KeyType="Steam Key",          EstimatedGameplayHours=80,  IsFreeToPlay=false, MetacriticScore=85, Description="Ești un pitic spațial angajat al corporației Deep Rock Galactic, trimis pe planeta Hoxxes IV pentru a mina minerale valoroase printre hordele de insecte extraterestre. Jocul co-op pentru 1-4 jucători oferă misiuni procedurale în peșteri complet distrugibile, 4 clase distincte (Driller, Gunner, Scout, Engineer) și o atmosferă de camaraderie aparte. Rock and Stone!", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/548430/header.jpg"  },
            new Game { Id=22, Platforms="PC / PS4 / Xbox One / Nintendo Switch", Title="Celeste",                       Genre="Platformer", Tags="Platformer, Indie, Difficult, Emotional, Pixel Art, 2D, Mental Health", Developer="Maddy Makes Games", Publisher="Maddy Makes Games", KeyType="Steam Key",       EstimatedGameplayHours=12,  IsFreeToPlay=false, MetacriticScore=94, Description="Madeline, o tânără care se luptă cu anxietatea, decide să escaladeze Muntele Celeste. Ceea ce pare o provocare fizică devine o metaforă profundă despre sănătatea mintală, auto-acceptare și depășirea limitelor interioare. Cu un sistem de platforming precis ca un bisturiu, câteva sute de camere perfecte și un soundtrack electronic evocator, Celeste este un joc care rămâne în minte mult timp după terminare.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/504230/header.jpg"  },
            new Game { Id=23, Platforms="PC / PS4 / Xbox One / Nintendo Switch", Title="Warframe",                      Genre="Action", Tags="Free to Play, Action, Space, Shooter, Multiplayer, RPG, Third Person", Developer="Digital Extremes", Publisher="Digital Extremes", KeyType="Free to Play",           EstimatedGameplayHours=600, IsFreeToPlay=true,  MetacriticScore=79, Description="Trezit din somn după secole, ești un Tenno — un războinic antic care controlează o armură vie numită Warframe. Luptând împotriva a trei facțiuni rivale în sistemul solar, colectezi resurse, îți îmbunătățești arsenalul masiv și deblochezi noi Warframe-uri, fiecare cu abilități unice. Complet gratuit, Warframe oferă sute de ore de conținut și este actualizat regulat cu lore extins și misiuni noi.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/230410/header.jpg"  },
            new Game { Id=24, Platforms="PC / Xbox / Nintendo Switch / Mobile", Title="Vampire Survivors",             Genre="Roguelite", Tags="Roguelite, Bullet Hell, Casual, Indie, Auto-Attack, Retro, Addictive", Developer="poncle", Publisher="poncle", KeyType="Steam Key",        EstimatedGameplayHours=50,  IsFreeToPlay=false, MetacriticScore=86, Description="Supraviețuiește valurilor nesfârșite de monștri colectând arme care se activează automat și evoluează în combinații devastatoare. Simplu la suprafață, Vampire Survivors ascunde o profunzime surprinzătoare: zeci de personaje, sute de obiecte, hărți secrete și arcane ce transformă complet gameplay-ul. La un preț simbolic, este unul dintre cele mai addictive jocuri lansate în ultimii ani.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/1794680/header.jpg" },
            new Game { Id=25, Platforms="PC / PS4 / PS5", Title="Disco Elysium",                 Genre="RPG", Tags="RPG, Detective, Political, Unique, Dialogue Heavy, Isometric, Indie", Developer="ZA/UM", Publisher="ZA/UM", KeyType="Steam Key",              EstimatedGameplayHours=28,  IsFreeToPlay=false, MetacriticScore=97, Description="Te trezești într-o cameră de hotel cu amnezie completă. Ești un detectiv — sau poate erai. În Revachol, un oraș port decăzut, investighezi o crimă în timp ce reconstruiești cine ești prin 24 de abilități ale psihicului tău care îți vorbesc în cap. Fără combat tradițional, Disco Elysium pune tot accentul pe dialog, rolls de abilități și consecințe ale alegerilor, livrând cel mai bogat worldbuilding și cea mai originală scriere din istoria RPG-urilor.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/632470/header.jpg"  },
            new Game { Id=26, Platforms="PC / PS4 / Xbox One", Title="Monster Hunter: World",         Genre="Action RPG", Tags="Action RPG, Hunting, Co-op, Crafting, Third Person, Open World, Capcom", Developer="Capcom", Publisher="Capcom", KeyType="Steam Key",       EstimatedGameplayHours=130, IsFreeToPlay=false, MetacriticScore=90, Description="Ai primit o misiune în New World — o insulă necartografiată populată de monștri colosali. Vânează, studiază și capturează creaturi spectaculoase, folosind materialele obținute pentru a crafta arme și armuri mai puternice. Cu 14 tipuri de arme distincte, un ecosistem viu în care monștrii interacționează între ei și misiuni co-op pentru 4 jucători, Monster Hunter: World este punctul de intrare perfect în serie.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/582010/header.jpg"  },
            new Game { Id=27, Platforms="PC / PS4 / PS5 / Xbox One / Xbox Series X", Title="DOOM Eternal",                  Genre="FPS", Tags="FPS, Action, Shooter, Fast-Paced, Hell, Metal, Resource Management", Developer="id Software", Publisher="Bethesda Softworks", KeyType="Steam Key",              EstimatedGameplayHours=22,  IsFreeToPlay=false, MetacriticScore=88, Description="Ești Doom Slayer, singura forță care se opune invaziei demonice ce a transformat Pământul în iad. DOOM Eternal redefinește shooter-ul de acțiune — nu poți sta pe loc, ești obligat să te miști constant, să gestionezi resursele prin glorie kills, chainsaw și flame belch și să înfrunți horde de demoni cu reflexe și strategie. Soundtrack-ul metal compus de Mick Gordon amplifică fiecare moment.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/782330/header.jpg"  },
            new Game { Id=28, Platforms="PC / PS4 / Xbox One / Nintendo Switch", Title="Divinity: Original Sin 2",      Genre="RPG", Tags="RPG, Turn-Based, Fantasy, Co-op, Story Rich, Isometric, Tactical", Developer="Larian Studios", Publisher="Larian Studios", KeyType="Steam Key / GOG Key",              EstimatedGameplayHours=100, IsFreeToPlay=false, MetacriticScore=93, Description="Ești un Sourceror — cineva cu capacitatea de a folosi puterea primordială Source — prins într-o lume care te vede ca pe un pericol. Într-o aventură epică cu patru personaje complet personalizabile, fiecare decizie are consecințe majore. Sistemul elemental permite combinații creative în luptă (apa + electricitate = electrocutare de masă), iar modul co-op pentru 4 jucători online este o experiență de neegalat.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/435150/header.jpg"  },
            new Game { Id=29, Platforms="PC", Title="Noita",                         Genre="Roguelite", Tags="Roguelite, Physics, Magic, Pixel Art, Procedural, Wand, Challenging", Developer="Nolla Games", Publisher="Nolla Games", KeyType="Steam Key",        EstimatedGameplayHours=200, IsFreeToPlay=false, MetacriticScore=84, Description="Noita este un joc magic în care fiecare pixel din lume este simulat fizic. Ca un vrăjitor ce coboară în adâncuri, creezi wand-uri cu vrăji combinate în moduri insane — poți crea o explozie nucleară din greșeală sau îți poți transforma propria sânge în acid. Lumea este generată procedural, secretele sunt nenumărate și fiecare moarte este o lecție. Cel mai complex sistem de fizică voxel din gaming.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/881100/header.jpg"  },
            new Game { Id=30, Platforms="PC / PS4 / Xbox One / Nintendo Switch", Title="Risk of Rain 2",                Genre="Roguelite", Tags="Roguelite, Shooter, 3D, Co-op, Sci-Fi, Procedural, Loot", Developer="Hopoo Games", Publisher="Gearbox Publishing", KeyType="Steam Key",        EstimatedGameplayHours=70,  IsFreeToPlay=false, MetacriticScore=84, Description="Blocat pe o planetă aliena ostilă, lupți să supraviețuiești valurilor de inamici tot mai puternici în timp ce colectezi obiecte cu efecte care se multiplică exponențial. Risk of Rain 2 face tranziția de la 2D la 3D păstrând mecanica de core — cu cât durează mai mult, cu atât totul devine mai haotic și mai puternic. Co-op pentru 4 jucători și un roster de supraviețuitori unici garantează sute de ore de replayability.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/632360/header.jpg"  },
            new Game { Id=31, Platforms="PC / PS5 / Xbox Series X", Title="Resident Evil 4 Remake",        Genre="Survival Horror", Tags="Survival Horror, Action, Third Person, Horror, Remake, Capcom, Shooting", Developer="Capcom", Publisher="Capcom", KeyType="Steam Key",  EstimatedGameplayHours=20,  IsFreeToPlay=false, MetacriticScore=93, Description="Leon S. Kennedy este trimis în Spania rurală pentru a recupera fiica Președintelui SUA, răpită de un cult misterios numit Los Iluminados. Remake-ul din 2023 reconstruiește complet clasicul din 2005 cu grafice de ultimă generație, un combat sistem modernizat, o povesteaprofundată și secvențe noi care extind experiența originală. Considerat unul dintre cele mai bune remake-uri din istoria jocurilor.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/2050650/header.jpg" },
            new Game { Id=32, Platforms="PC / PS4 / PS5 / Xbox One / Xbox Series X / Nintendo Switch", Title="Persona 5 Royal",               Genre="JRPG", Tags="JRPG, Anime, Turn-Based, Social Sim, Tokyo, Stylish, Atlus", Developer="Atlus", Publisher="Sega", KeyType="Steam Key",             EstimatedGameplayHours=110, IsFreeToPlay=false, MetacriticScore=95, Description="Ești un student transferat în Tokyo care descoperă un tărâm psihic ascuns — Metaverse — în care poți fura 'comori' din inimile adulților corupți pentru a-i face să-și recunoască crimele. Ca liderul Phantom Thieves of Hearts, trăiești o dublă viață: zi de zi ești un elev obișnuit, noaptea ești un hoț de inimi stilat. Cu o estetică de neuitat, o coloană sonoră jazz electrizantă și o scriitură excepțională.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/1687950/header.jpg" },
            new Game { Id=33, Platforms="PC / Xbox One / PS4 / Nintendo Switch", Title="Cuphead",                       Genre="Run and Gun", Tags="Run and Gun, 1930s Animation, Difficult, Boss Rush, Indie, Co-op, Cartoon", Developer="Studio MDHR", Publisher="Studio MDHR", KeyType="Steam Key",      EstimatedGameplayHours=18,  IsFreeToPlay=false, MetacriticScore=88, Description="Cuphead și Mugman, doi frați nepăsători, pierd un pariu cu Diavolul și sunt nevoiți să colecteze sufletele datornicilor pentru a-și plăti datoria. Inspirat vizual din animațiile Fleischer Studios ale anilor 1930, fiecare boss este o capodoperă animată manual. Jocul este renumit pentru dificultatea sa ridicată și pentru boss fights creative, fiecare cu pattern-uri multiple de atac.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/268910/header.jpg"  },
            new Game { Id=34, Platforms="PC", Title="Factorio",                      Genre="Strategy", Tags="Strategy, Automation, Factory, Base Building, Sci-Fi, Complex, Indie", Developer="Wube Software", Publisher="Wube Software", KeyType="Steam Key",         EstimatedGameplayHours=200, IsFreeToPlay=false, MetacriticScore=90, Description="Blocat pe o planetă aliena, construiești și gestionezi o fabrică automată care extrage resurse, le procesează și produce rachete pentru a scăpa. Factorio este esența automatizării: începi cu mâinile goale și ajungi să construiești rețele complexe de benzi transportoare, roboți industriali și reactoare nucleare. Extrem de addictiv — 'o mai joc puțin' devine invariabil alte 3 ore.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/427520/header.jpg"  },
            new Game { Id=35, Platforms="PC / PS4 / PS5 / Xbox One / Xbox Series X / Nintendo Switch", Title="Dead Cells",                    Genre="Roguelite", Tags="Roguelite, Metroidvania, Action, Indie, Pixel Art, Fast-Paced, Challenging", Developer="Motion Twin", Publisher="Motion Twin", KeyType="Steam Key",        EstimatedGameplayHours=50,  IsFreeToPlay=false, MetacriticScore=89, Description="Controlezi o masă de celule care reanimează un corp decapitat și explorezi un castel în continuă schimbare. Dead Cells îmbină roguelite-ul cu metroidvania — fiecare run este diferit, dar poți debloca permanent rute noi și abilități care schimbă parcursul. Combatul fluid, responsive și precis, împreună cu o varietate enormă de arme și build-uri, te țin captivat sute de ore.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/588650/header.jpg"  },
            new Game { Id=36, Platforms="PC / PS4 / PS5 / Xbox One / Xbox Series X", Title="Subnautica",                    Genre="Survival", Tags="Survival, Exploration, Underwater, Sci-Fi, Open World, Building, No Combat", Developer="Unknown Worlds Entertainment", Publisher="Unknown Worlds Entertainment", KeyType="Steam Key",         EstimatedGameplayHours=45,  IsFreeToPlay=false, MetacriticScore=87, Description="Supraviețuiești pe o planetă acoperită de ocean după ce nava ta s-a prăbușit. Scufundă-te în adâncuri, colectează resurse, construiește baze subacvatice și explorează bioame pline de creaturi spectaculoase — de la recifi de corali superficiali până la adâncuri abisale întunecoase. Subnautica îmbină supraviețuirea cu explorarea și o poveste de știință ficțiune captivantă, totul fără nicio luptă forțată.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/264710/header.jpg"  },
            new Game { Id=37, Platforms="PC", Title="Phasmophobia",                  Genre="Horror", Tags="Horror, Co-op, Ghost Hunting, Multiplayer, Psychological, Early Access, VR", Developer="Kinetic Games", Publisher="Kinetic Games", KeyType="Steam Key",           EstimatedGameplayHours=80,  IsFreeToPlay=false, MetacriticScore=80, Description="Ca investigator paranormal, intri în locații bântuite alături de până la 3 colegi pentru a identifica tipul de fantomă folosind echipamente reale de ghost hunting: EMF reader, spirit box, camere termice și UV lights. Fantomele răspund la vocea ta și pot deveni agresive, declanșând hunt-uri în care trebuie să te ascunzi sau să fugi. Atmosfera de groază autentică și varietatea de fantome asigură o experiență de fiecare dată diferită.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/739630/header.jpg"  },
            new Game { Id=38, Platforms="PC / PS4 / PS5 / Xbox One / Xbox Series X", Title="It Takes Two",                  Genre="Co-op Adventure", Tags="Co-op, Platformer, Couple, Story Rich, Puzzle, GOTY 2021, EA", Developer="Hazelight Studios", Publisher="Electronic Arts", KeyType="Steam Key",  EstimatedGameplayHours=12,  IsFreeToPlay=false, MetacriticScore=89, Description="Cody și May, un cuplu pe punctul de a divorța, sunt transformați magic în păpuși de o vrajă a fiicei lor și trebuie să colaboreze pentru a reveni la forma umană. Fiecare dintre cele 10+ capitole introduce o mecanică de gameplay complet nouă — de la platforming la shooter, de la puzzle-uri la lupte cu boss-uri. Câștigător al premiului Game of the Year 2021, It Takes Two este cel mai bun joc co-op creat vreodată.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/1426210/header.jpg" },
            new Game { Id=39, Platforms="PC / Mobile", Title="Plague Inc: Evolved",           Genre="Strategy", Tags="Strategy, Simulation, Pandemic, Educational, Unique, Indie, Ndemic", Developer="Ndemic Creations", Publisher="Ndemic Creations", KeyType="Steam Key",         EstimatedGameplayHours=20,  IsFreeToPlay=false, MetacriticScore=80, Description="În Plague Inc: Evolved ești un agent patogen — bacterie, virus, ciupercă sau altceva — cu un singur scop: infectarea și eliminarea întregii populații umane înainte ca oamenii de știință să dezvolte un leac. Evoluezi transmiterea, simptomele și rezistența la medicamente în timp ce te adaptezi la clima, infrastructura și reacțiile guvernamentale ale fiecărei țări. Un simulator strategic unic care a câștigat notorietate mondială în 2020.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/246620/header.jpg"  },
            new Game { Id=40, Platforms="PC / Xbox One / Xbox Series X", Title="Forza Horizon 5",               Genre="Racing", Tags="Racing, Open World, Cars, Arcade, Mexico, Beautiful, Xbox", Developer="Playground Games", Publisher="Xbox Game Studios", KeyType="Steam Key / Xbox Key",           EstimatedGameplayHours=60,  IsFreeToPlay=false, MetacriticScore=92, Description="Forza Horizon 5 te plasează în Mexic — una dintre cele mai diverse și spectaculoase hărți din istoria jocurilor de curse. Conduce peste 500 de mașini licențiate din 100+ producători pe plaje, junglă tropicală, deșert, vulcani activi și orașe coloniale. Cu un ciclu meteorologic dinamic, sezoane săptămânale, co-op și PvP pentru zeci de jucători și un editor de curse bogat, FH5 este standardul de aur al racing-ului arcade.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/1551360/header.jpg" },

            // ── Ediții speciale separate ──────────────────────────────────────
            new Game { Id=41, Platforms="PC", Title="Minecraft",                     Edition="Java Edition",           Genre="Sandbox", Tags="Sandbox, Crafting, Survival, Mods, PC Only, Classic, Multiplayer", Developer="Mojang Studios", Publisher="Xbox Game Studios", KeyType="Microsoft/Mojang Key",          EstimatedGameplayHours=200, IsFreeToPlay=false, MetacriticScore=93, Description="Minecraft Java Edition este versiunea originală PC, cu suport complet pentru moduri, resurse packs și servere community. Joci cu alți jucători PC, ai acces la toate versiunile istorice (snapshots) și la un ecosistem imens de moduri create de comunitate — de la simpli QoL mods până la total conversions. Ideal pentru jucătorii care vor customizare maximă.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/1672970/header.jpg" },
            new Game { Id=42, Platforms="PC / Xbox / PS4 / PS5 / Nintendo Switch", Title="Minecraft",                     Edition="Bedrock Edition",         Genre="Sandbox", Tags="Sandbox, Cross-Play, Console, Marketplace, Survival, Building, Family", Developer="Mojang Studios", Publisher="Xbox Game Studios", KeyType="Microsoft/Mojang Key",          EstimatedGameplayHours=200, IsFreeToPlay=false, MetacriticScore=91, Description="Minecraft Bedrock Edition permite cross-play complet între PC, Xbox, PlayStation, Nintendo Switch și mobil (iOS/Android). Marketplace oficial cu hărți, skinuri și resurse packs plătite. Suport pentru Realms (servere oficiale Mojang) și multiplayer cross-platform fără configurație. Varianta recomandată dacă vrei să joci cu prieteni pe console.", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/1672970/header.jpg" },
            new Game { Id=43, Platforms="PC / PS5 / Xbox Series X", Title="Grand Theft Auto V",            Edition="Enhanced Edition",        Genre="Action Adventure", Tags="Open World, Action, Crime, Next-Gen, Ray Tracing, Rockstar, GTA Online", Developer="Rockstar North", Publisher="Rockstar Games", KeyType="Steam Key / Rockstar Key", EstimatedGameplayHours=80,  IsFreeToPlay=false, MetacriticScore=97, Description="GTA V Enhanced Edition este versiunea next-gen pentru PC modern, cu ray-tracing, DLSS/FSR, texturi 4K și framerate up to 60fps stabil. Include toate îmbunătățirile grafice ale ediției PS5/Xbox Series X, plus Career Builder pentru GTA Online care îți oferă 4 milioane GTA$ la start pentru a-ți alege rapid o cale de joc (motociclist, mafiot etc.).", HeaderImageUrl="https://cdn.akamai.steamstatic.com/steam/apps/271590/header.jpg"  }
        );

        // Prețuri actualizate: Aprilie 2026 (RON, curs EUR≈4.97, USD≈4.62)
        var d = new DateTime(2026, 4, 19, 0, 0, 0, DateTimeKind.Utc);
        int pid = 1;

        var prices = new List<(int gid, int sid, decimal price, string link)>
        {
            // ── 1. Witcher 3 — în promo Spring Sale Steam ────────────────────
            (1,1, 19.99m, "https://store.steampowered.com/app/292030"),    // Steam (75% off Spring Sale)
            (1,2, 14.90m, "https://www.kinguin.net/search?q=the+witcher+3+wild+hunt+steam&platform=3&sort=Price_ASC&hideUnavailable=1"),       // Kinguin
            (1,3, 13.50m, "https://www.cdkeys.com/the-witcher-3-wild-hunt-game-of-the-year-edition-goty-pc-cd-key"),// CDKeys
            (1,4, 17.49m, "https://www.gog.com/game/the_witcher_3_wild_hunt"), // GOG
            (1,5, 12.80m, "https://www.eneba.com/gog-the-witcher-3-wild-hunt-complete-edition-pc-gog-key-global"),    // Eneba
            (1,6, 11.90m, "https://www.g2a.com/the-witcher-3-wild-hunt-p10000000663"),      // G2A
            (1,7, 13.20m, "https://www.gamivo.com/product/the-witcher-3-wild-hunt-1"),     // Gamivo
            (1,8, 11.50m, "https://www.hrkgame.com/en/product/the-witcher-3-wild-hunt-game-of-the-year-edition"), // HRK

            // ── 2. Cyberpunk 2077 ─────────────────────────────────────────────
            // ── 2. Cyberpunk 2077 — preț standard apr 2026 ───────────────────
            (2,1,119.99m, "https://store.steampowered.com/app/1091500"),
            (2,2, 72.50m, "https://www.kinguin.net/search?q=cyberpunk+2077+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (2,3, 63.90m, "https://www.cdkeys.com/cyberpunk-2077-pc"),
            (2,5, 59.80m, "https://www.eneba.com/steam-cyberpunk-2077-pc-steam-key-global"),
            (2,6, 57.40m, "https://www.g2a.com/cyberpunk-2077-p10000156543"),
            (2,7, 61.20m, "https://www.gamivo.com/product/cyberpunk-2077"),
            (2,8, 55.90m, "https://www.hrkgame.com/en/product/cyberpunk-2077"),

            // ── 4. Elden Ring — GOTY edition apr 2026 ────────────────────────
            (4,1,174.99m, "https://store.steampowered.com/app/1245620"),
            (4,2,109.80m, "https://www.kinguin.net/search?q=elden+ring+pc+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (4,3, 97.50m, "https://www.cdkeys.com/elden-ring-pc"),
            (4,5, 93.40m, "https://www.eneba.com/steam-elden-ring-steam-key-global"),
            (4,6, 89.90m, "https://www.g2a.com/elden-ring-p10000273674"),
            (4,7, 95.70m, "https://www.gamivo.com/product/elden-ring"),
            (4,8, 87.50m, "https://www.hrkgame.com/en/product/elden-ring"),

            // ── 5. Baldur's Gate 3 — Standard Edition apr 2026 ───────────────
            (5,1,224.99m, "https://store.steampowered.com/app/1086940"),
            (5,3,159.90m, "https://www.cdkeys.com/baldur-s-gate-3-pc"),
            (5,4,174.90m, "https://www.gog.com/game/baldurs_gate_3"),
            (5,5,149.80m, "https://www.eneba.com/steam-baldurs-gate-3-pc-steam-key-global"),
            (5,6,144.50m, "https://www.g2a.com/baldurs-gate-3-p10000206664"),
            (5,7,152.30m, "https://www.gamivo.com/product/baldurs-gate-iii"),
            (5,8,141.20m, "https://www.hrkgame.com/en/product/baldurs-gate-3-steam-account"),

            // ── 6. Stardew Valley — preț neschimbat ──────────────────────────
            (6,1, 29.99m, "https://store.steampowered.com/app/413150"),
            (6,2, 18.40m, "https://www.kinguin.net/search?q=stardew+valley+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (6,5, 15.90m, "https://www.eneba.com/steam-stardew-valley-steam-key-global"),
            (6,6, 14.30m, "https://www.g2a.com/stardew-valley-p10000011727"),
            (6,7, 16.50m, "https://www.gamivo.com/product/stardew-valley"),
            (6,8, 13.80m, "https://www.hrkgame.com/en/product/stardew-valley"),

            // ── 7. Hollow Knight — frecvent în promo ─────────────────────────
            (7,1, 14.99m, "https://store.steampowered.com/app/367520"),
            (7,2,  9.10m, "https://www.kinguin.net/search?q=hollow+knight+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (7,5,  8.20m, "https://www.eneba.com/steam-hollow-knight-steam-key-global"),
            (7,6,  7.40m, "https://www.g2a.com/hollow-knight-p10000034437"),
            (7,7,  8.60m, "https://www.gamivo.com/product/hollow-knight"),
            (7,8,  7.10m, "https://www.hrkgame.com/en/product/hollow-knight"),

            // ── 9. Red Dead Redemption 2 ──────────────────────────────────────
            (9,1,149.99m, "https://store.steampowered.com/app/1174180"),
            (9,2, 87.30m, "https://www.kinguin.net/search?q=red+dead+redemption+2+pc&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (9,3, 79.90m, "https://www.cdkeys.com/red-dead-redemption-2-pc"),
            (9,5, 76.40m, "https://www.eneba.com/steam-red-dead-redemption-2-special-edition-steam-key-global"),
            (9,6, 73.20m, "https://www.g2a.com/red-dead-redemption-2-p10000174280"),
            (9,7, 77.80m, "https://www.gamivo.com/product/red-dead-redemption-2"),
            (9,8, 71.50m, "https://www.hrkgame.com/en/product/red-dead-redemption-2"),

            // ── 10. Hades — preț stabil ───────────────────────────────────────
            (10,1, 54.99m, "https://store.steampowered.com/app/1145360"),
            (10,2, 33.50m, "https://www.kinguin.net/search?q=hades+steam+cd+key+global&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (10,4, 37.49m, "https://www.gog.com/game/hades"),
            (10,5, 30.80m, "https://www.eneba.com/steam-hades-steam-key-global"),
            (10,6, 28.90m, "https://www.g2a.com/hades-p10000192688"),
            (10,7, 31.70m, "https://www.gamivo.com/product/hades-steam-gift"),
            (10,8, 27.60m, "https://www.hrkgame.com/en/product/hades"),

            // ── 11. Terraria — clasic ieftin ──────────────────────────────────
            (11,1, 19.99m, "https://store.steampowered.com/app/105600"),
            (11,2, 10.60m, "https://www.kinguin.net/search?q=terraria+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (11,5,  9.10m, "https://www.eneba.com/steam-terraria-steam-key-global"),
            (11,6,  8.40m, "https://www.g2a.com/terraria-p10000000238"),
            (11,7,  9.50m, "https://www.gamivo.com/product/terraria-1"),
            (11,8,  8.10m, "https://www.hrkgame.com/en/product/terraria"),

            // ── 13. Dark Souls III ────────────────────────────────────────────
            (13,1, 99.99m, "https://store.steampowered.com/app/374320"),
            (13,2, 58.90m, "https://www.kinguin.net/search?q=dark+souls+3+fire+fades+steam&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (13,3, 53.40m, "https://www.cdkeys.com/dark-souls-iii-the-fire-fades-edition-pc"),
            (13,5, 49.80m, "https://www.eneba.com/steam-dark-souls-3-the-fire-fades-edition-steam-key-global"),
            (13,6, 47.30m, "https://www.g2a.com/dark-souls-iii-fire-fades-edition-p10000035623"),
            (13,7, 51.60m, "https://www.gamivo.com/product/dark-souls-iii-ru-cis"),
            (13,8, 45.90m, "https://www.hrkgame.com/en/product/dark-souls-3-the-fire-fades-goty"),

            // ── 14. God of War ────────────────────────────────────────────────
            (14,1,139.99m, "https://store.steampowered.com/app/1593500"),
            (14,2, 87.60m, "https://www.kinguin.net/search?q=god+of+war+pc+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (14,5, 83.40m, "https://www.eneba.com/steam-god-of-war-pc-steam-key-global"),
            (14,6, 79.80m, "https://www.g2a.com/god-of-war-p10000152407"),
            (14,7, 84.90m, "https://www.gamivo.com/product/god-of-war-steam"),
            (14,8, 77.50m, "https://www.hrkgame.com/en/product/god-of-war"),

            // ── 15. Portal 2 ──────────────────────────────────────────────────
            (15,1, 19.99m, "https://store.steampowered.com/app/620"),
            (15,4, 14.99m, "https://www.gog.com/game/portal_2"),
            (15,5, 10.70m, "https://www.eneba.com/steam-portal-2-steam-key-global"),
            (15,6,  9.90m, "https://www.g2a.com/portal-2-p10000001119"),
            (15,7, 11.20m, "https://www.gamivo.com/product/portal-2-steam-gift"),
            (15,8,  9.50m, "https://www.hrkgame.com/en/product/portal-2"),

            // ── 16. Minecraft Java & Bedrock ──────────────────────────────────
            (16,1,109.99m, "https://store.steampowered.com/app/1672970"),
            (16,3, 85.40m, "https://www.cdkeys.com/minecraft-java-bedrock-edition-pc"),
            (16,5, 81.20m, "https://www.eneba.com/other-minecraft-java-bedrock-edition-pc-official-website-key-global"),
            (16,6, 78.60m, "https://www.g2a.com/minecraft-java-bedrock-edition-p10000326476"),
            (16,7, 83.50m, "https://www.gamivo.com/product/minecraft-java-bedrock-edition-xbox-pc-global-xboxwindows-en-bedrock"),
            (16,8, 76.80m, "https://www.hrkgame.com/en/product/minecraft"),

            // ── 17. Sekiro ────────────────────────────────────────────────────
            (17,1,159.99m, "https://store.steampowered.com/app/814380"),
            (17,2, 96.40m, "https://www.kinguin.net/search?q=sekiro+shadows+die+twice+steam&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (17,5, 91.80m, "https://www.eneba.com/steam-sekiro-shadows-die-twice-steam-key-global"),
            (17,6, 87.90m, "https://www.g2a.com/sekiro-shadows-die-twice-goty-edition-p10000171455"),
            (17,7, 93.60m, "https://www.gamivo.com/product/sekiro-shadows-die-twice"),
            (17,8, 85.40m, "https://www.hrkgame.com/en/product/sekiro-shadows-die-twice"),

            // ── 18. Mass Effect Legendary Edition ────────────────────────────
            (18,1,174.99m, "https://store.steampowered.com/app/1328670"),
            (18,3,113.40m, "https://www.cdkeys.com/mass-effect-legendary-edition"),
            (18,5,107.80m, "https://www.eneba.com/steam-mass-effect-legendary-edition-steam-key-global"),
            (18,6,103.50m, "https://www.g2a.com/mass-effect-legendary-edition-p10000237064"),
            (18,7,109.90m, "https://www.gamivo.com/product/mass-effect-remastered-legendary-edition"),
            (18,8,101.20m, "https://www.hrkgame.com/en/product/mass-effect-legendary-edition-en"),

            // ── 19. GTA V — titlu vechi, preț mic ────────────────────────────
            (19,1, 49.99m, "https://store.steampowered.com/app/271590"),
            (19,2, 27.80m, "https://www.kinguin.net/search?q=grand+theft+auto+v+premium+steam&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (19,3, 25.60m, "https://www.cdkeys.com/grand-theft-auto-v-gta-5-pc"),
            (19,5, 23.40m, "https://www.eneba.com/steam-grand-theft-auto-v-pc-steam-key-global"),
            (19,6, 21.90m, "https://www.g2a.com/grand-theft-auto-v-p10000000788"),
            (19,7, 24.50m, "https://www.gamivo.com/product/grand-theft-auto-v-gta-5"),
            (19,8, 21.10m, "https://www.hrkgame.com/en/product/grand-theft-auto-v-premium-online-edition"),

            // ── 20. Ori and the Will of the Wisps ────────────────────────────
            (20,1, 44.99m, "https://store.steampowered.com/app/1057090"),
            (20,2, 26.90m, "https://www.kinguin.net/search?q=ori+will+of+the+wisps+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (20,5, 24.30m, "https://www.eneba.com/steam-ori-and-the-will-of-the-wisps-steam-key-pc-global"),
            (20,6, 22.80m, "https://www.g2a.com/ori-and-the-will-of-the-wisps-p10000192737"),
            (20,7, 25.10m, "https://www.gamivo.com/product/ori-and-the-will-of-the-wisps"),
            (20,8, 21.60m, "https://www.hrkgame.com/en/product/ori-and-the-will-of-the-wisps"),

            // ── 21. Deep Rock Galactic ────────────────────────────────────────
            (21,1, 74.99m, "https://store.steampowered.com/app/548430"),
            (21,2, 46.80m, "https://www.kinguin.net/search?q=deep+rock+galactic+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (21,5, 43.20m, "https://www.eneba.com/steam-deep-rock-galactic-steam-key-global"),
            (21,6, 41.30m, "https://www.g2a.com/deep-rock-galactic-p10000081171"),
            (21,7, 44.50m, "https://www.gamivo.com/product/deep-rock-galactic"),
            (21,8, 39.90m, "https://www.hrkgame.com/en/product/deep-rock-galactic"),

            // ── 22. Celeste ───────────────────────────────────────────────────
            (22,1, 24.99m, "https://store.steampowered.com/app/504230"),
            (22,4, 19.99m, "https://www.gog.com/game/celeste"),
            (22,5, 13.60m, "https://www.eneba.com/steam-celeste-steam-key-global"),
            (22,6, 12.80m, "https://www.g2a.com/celeste-p10000135047"),
            (22,7, 14.10m, "https://www.gamivo.com/product/celeste-steam"),
            (22,8, 12.30m, "https://www.hrkgame.com/en/product/celeste"),

            // ── 24. Vampire Survivors ─────────────────────────────────────────
            (24,1, 19.99m, "https://store.steampowered.com/app/1794680"),
            (24,2, 11.40m, "https://www.kinguin.net/search?q=vampire+survivors+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (24,5,  9.80m, "https://www.eneba.com/steam-vampire-survivors-pc-steam-key-global"),
            (24,6,  9.10m, "https://www.g2a.com/vampire-survivors-p10000302266"),
            (24,7, 10.30m, "https://www.gamivo.com/product/vampire-survivors"),
            (24,8,  8.70m, "https://www.hrkgame.com/en/product/vampire-survivors"),

            // ── 25. Disco Elysium ─────────────────────────────────────────────
            (25,1, 64.99m, "https://store.steampowered.com/app/632470"),
            (25,4, 52.49m, "https://www.gog.com/game/disco_elysium"),
            (25,5, 45.60m, "https://www.eneba.com/steam-disco-elysium-the-final-cut-pc-steam-key-global"),
            (25,6, 43.10m, "https://www.g2a.com/disco-elysium-p10000191524"),
            (25,7, 47.30m, "https://www.gamivo.com/product/disco-elysium-gog"),
            (25,8, 41.80m, "https://www.hrkgame.com/en/product/disco-elysium"),

            // ── 26. Monster Hunter: World ─────────────────────────────────────
            (26,1, 99.99m, "https://store.steampowered.com/app/582010"),
            (26,2, 57.30m, "https://www.kinguin.net/search?q=monster+hunter+world+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (26,3, 52.80m, "https://www.cdkeys.com/monster-hunter-world-pc"),
            (26,5, 49.40m, "https://www.eneba.com/steam-monster-hunter-world-steam-key-global"),
            (26,6, 47.10m, "https://www.g2a.com/monster-hunter-world-p10000084263"),
            (26,7, 50.90m, "https://www.gamivo.com/product/monster-hunter-world"),
            (26,8, 45.60m, "https://www.hrkgame.com/en/product/monster-hunter-world"),

            // ── 27. DOOM Eternal ──────────────────────────────────────────────
            (27,1, 84.99m, "https://store.steampowered.com/app/782330"),
            (27,2, 48.70m, "https://www.kinguin.net/search?q=doom+eternal+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (27,3, 44.90m, "https://www.cdkeys.com/doom-eternal-pc"),
            (27,5, 41.60m, "https://www.eneba.com/steam-doom-eternal-steam-key-global"),
            (27,6, 39.40m, "https://www.g2a.com/doom-eternal-p10000188637"),
            (27,7, 43.20m, "https://www.gamivo.com/product/doom-eternal-global-steam"),
            (27,8, 38.10m, "https://www.hrkgame.com/en/product/doom-eternal"),

            // ── 28. Divinity: Original Sin 2 ──────────────────────────────────
            (28,1, 89.99m, "https://store.steampowered.com/app/435150"),
            (28,2, 50.30m, "https://www.kinguin.net/search?q=divinity+original+sin+2+definitive+steam&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (28,4, 64.99m, "https://www.gog.com/game/divinity_original_sin_2"),
            (28,5, 47.10m, "https://www.eneba.com/gog-divinity-original-sin-2-definitive-edition-gog-key-global"),
            (28,6, 44.80m, "https://www.g2a.com/divinity-original-sin-2-p10000027719"),
            (28,7, 48.90m, "https://www.gamivo.com/product/divinity-original-sin-2-gog"),
            (28,8, 43.20m, "https://www.hrkgame.com/en/product/divinity-original-sin-2-steam-account"),

            // ── 29. Noita ─────────────────────────────────────────────────────
            (29,1, 34.99m, "https://store.steampowered.com/app/881100"),
            (29,2, 21.30m, "https://www.kinguin.net/search?q=noita+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (29,5, 19.40m, "https://www.eneba.com/steam-noita-steam-key-global"),
            (29,6, 18.10m, "https://www.g2a.com/noita-p10000190811"),
            (29,7, 20.20m, "https://www.gamivo.com/product/noita"),
            (29,8, 17.20m, "https://www.hrkgame.com/en/product/noita"),

            // ── 30. Risk of Rain 2 ────────────────────────────────────────────
            (30,1, 44.99m, "https://store.steampowered.com/app/632360"),
            (30,2, 27.50m, "https://www.kinguin.net/search?q=risk+of+rain+2+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (30,5, 25.60m, "https://www.eneba.com/steam-risk-of-rain-2-steam-key-global"),
            (30,6, 23.90m, "https://www.g2a.com/risk-of-rain-2-p10000186331"),
            (30,7, 26.40m, "https://www.gamivo.com/product/risk-of-rain-2-en"),
            (30,8, 23.10m, "https://www.hrkgame.com/en/product/risk-of-rain-2"),

            // ── 31. Resident Evil 4 Remake ────────────────────────────────────
            (31,1,124.99m, "https://store.steampowered.com/app/2050650"),
            (31,2, 74.30m, "https://www.kinguin.net/search?q=resident+evil+4+remake+2023+steam&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (31,3, 68.90m, "https://www.cdkeys.com/resident-evil-4-remake"),
            (31,5, 64.50m, "https://www.eneba.com/steam-resident-evil-4-pc-steam-key-global"),
            (31,6, 61.80m, "https://www.g2a.com/resident-evil-4-remake-p10000337236"),
            (31,7, 66.70m, "https://www.gamivo.com/product/resident-evil-4-remake-pc-steam-global-en-de-fr-it-ja-ko-pt-ru-zh-es-zh-ar-standard"),
            (31,8, 59.90m, "https://www.hrkgame.com/en/product/resident-evil-4-remake-europe"),

            // ── 32. Persona 5 Royal ───────────────────────────────────────────
            (32,1,134.99m, "https://store.steampowered.com/app/1687950"),
            (32,2, 81.40m, "https://www.kinguin.net/search?q=persona+5+royal+pc+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (32,5, 76.30m, "https://www.eneba.com/steam-persona-5-royal-pc-steam-key-global"),
            (32,6, 73.10m, "https://www.g2a.com/persona-5-royal-p10000192991"),
            (32,7, 78.60m, "https://www.gamivo.com/product/persona-5-royal-pc-steam-global-en-standard"),
            (32,8, 71.20m, "https://www.hrkgame.com/en/product/persona-5-royal"),

            // ── 33. Cuphead — DLC The Delicious Last Course inclus ─────────────
            (33,1, 59.99m, "https://store.steampowered.com/app/268910"),
            (33,2, 33.80m, "https://www.kinguin.net/search?q=cuphead+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (33,5, 30.40m, "https://www.eneba.com/steam-cuphead-steam-key-global"),
            (33,6, 28.90m, "https://www.g2a.com/cuphead-p10000081315"),
            (33,7, 31.70m, "https://www.gamivo.com/product/cuphead"),
            (33,8, 27.60m, "https://www.hrkgame.com/en/product/cuphead"),

            // ── 34. Factorio — preț neschimbat oficial ────────────────────────
            (34,1, 99.99m, "https://store.steampowered.com/app/427520"),
            (34,5, 68.40m, "https://www.eneba.com/steam-factorio-steam-key-global"),
            (34,6, 65.30m, "https://www.g2a.com/factorio-space-age-p10000508183"),
            (34,7, 70.10m, "https://www.gamivo.com/product/factorio-space-age-pc-steam-global-standard"),
            (34,8, 63.80m, "https://www.hrkgame.com/en/product/factorio-space-age"),

            // ── 35. Dead Cells ────────────────────────────────────────────────
            (35,1, 44.99m, "https://store.steampowered.com/app/588650"),
            (35,2, 26.90m, "https://www.kinguin.net/search?q=dead+cells+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (35,5, 24.30m, "https://www.eneba.com/steam-dead-cells-steam-key-global"),
            (35,6, 22.80m, "https://www.g2a.com/dead-cells-p10000041807"),
            (35,7, 25.10m, "https://www.gamivo.com/product/dead-cells"),
            (35,8, 21.50m, "https://www.hrkgame.com/en/product/dead-cells"),

            // ── 36. Subnautica ────────────────────────────────────────────────
            (36,1, 59.99m, "https://store.steampowered.com/app/264710"),
            (36,2, 35.60m, "https://www.kinguin.net/search?q=subnautica+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (36,5, 32.80m, "https://www.eneba.com/steam-subnautica-steam-key-global"),
            (36,6, 31.10m, "https://www.g2a.com/subnautica-p10000015252"),
            (36,7, 33.90m, "https://www.gamivo.com/product/subnautica"),
            (36,8, 29.70m, "https://www.hrkgame.com/en/product/subnautica"),

            // ── 37. Phasmophobia ──────────────────────────────────────────────
            (37,1, 39.99m, "https://store.steampowered.com/app/739630"),
            (37,2, 23.80m, "https://www.kinguin.net/search?q=phasmophobia+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (37,5, 21.40m, "https://www.eneba.com/steam-phasmophobia-steam-key-global"),
            (37,6, 20.10m, "https://www.g2a.com/phasmophobia-p10000218773"),
            (37,7, 22.30m, "https://www.gamivo.com/product/phasmophobia-steam-gift"),
            (37,8, 19.20m, "https://www.hrkgame.com/en/product/phasmophobia"),

            // ── 38. It Takes Two ──────────────────────────────────────────────
            (38,1, 89.99m, "https://store.steampowered.com/app/1426210"),
            (38,2, 51.60m, "https://www.kinguin.net/search?q=it+takes+two+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (38,3, 47.80m, "https://www.cdkeys.com/it-takes-two-pc"),
            (38,5, 44.30m, "https://www.eneba.com/steam-it-takes-two-steam-key-global"),
            (38,6, 44.00m, "https://www.g2a.com/it-takes-two-p10000221966"),
            (38,7, 48.00m, "https://www.gamivo.com/product/it-takes-two-steam"),
            (38,8, 43.00m, "https://www.hrkgame.com/en/product/it-takes-two"),

            // ── 39. Plague Inc: Evolved ───────────────────────────────────────
            (39,1, 19.99m, "https://store.steampowered.com/app/246620"),
            (39,5, 12.00m, "https://www.eneba.com/steam-plague-inc-evolved-steam-key-global"),
            (39,6, 11.00m, "https://www.g2a.com/plague-inc-evolved-p10000017547"),
            (39,7, 12.50m, "https://www.gamivo.com/product/plague-inc-evolved"),
            (39,8, 10.50m, "https://www.hrkgame.com/en/product/plague-inc-evolved"),

            // ── 40. Forza Horizon 5 ───────────────────────────────────────────
            (40,1,149.99m, "https://store.steampowered.com/app/1551360"),
            (40,2, 85.00m, "https://www.kinguin.net/search?q=forza+horizon+5+steam+cd+key&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (40,3, 79.00m, "https://www.cdkeys.com/forza-horizon-5-pc"),
            (40,5, 75.00m, "https://www.eneba.com/steam-forza-horizon-5-pc-steam-key-global"),
            (40,6, 72.00m, "https://www.g2a.com/forza-horizon-5-p10000256484"),
            (40,7, 77.00m, "https://www.gamivo.com/product/forza-horizon-5"),
            (40,8, 70.00m, "https://www.hrkgame.com/en/product/forza-horizon-5-xbox-one-xbox-series-x"),

            // ── 41. Minecraft Java Edition ────────────────────────────────────
            (41,1, 89.99m, "https://store.steampowered.com/app/1672970"),
            (41,3, 69.90m, "https://www.cdkeys.com/minecraft-java-edition"),
            (41,5, 65.40m, "https://www.eneba.com/other-minecraft-java-bedrock-edition-pc-official-website-key-global"),
            (41,6, 62.80m, "https://www.g2a.com/minecraft-java-bedrock-edition-p10000326476"),
            (41,7, 67.20m, "https://www.gamivo.com/product/minecraft-java-bedrock-edition-xbox-pc-global-xboxwindows-en-bedrock"),
            (41,8, 60.50m, "https://www.hrkgame.com/en/product/minecraft-java-bedrock-editionpc"),

            // ── 42. Minecraft Bedrock Edition ────────────────────────────────
            (42,1, 89.99m, "https://store.steampowered.com/app/1672970"),
            (42,2, 67.40m, "https://www.kinguin.net/search?q=minecraft+java+bedrock+edition+pc&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (42,3, 62.90m, "https://www.cdkeys.com/minecraft-bedrock-edition"),
            (42,5, 58.60m, "https://www.eneba.com/other-minecraft-java-bedrock-edition-pc-official-website-key-global"),
            (42,6, 56.10m, "https://www.g2a.com/minecraft-java-bedrock-edition-p10000326476"),
            (42,7, 60.30m, "https://www.gamivo.com/product/minecraft-java-bedrock-edition-xbox-pc-global-xboxwindows-en-bedrock"),
            (42,8, 54.20m, "https://www.hrkgame.com/en/product/minecraft-java-bedrock-editionpc"),

            // ── 43. GTA V Enhanced Edition ───────────────────────────────────
            (43,1, 59.99m, "https://store.steampowered.com/app/2699640"),
            (43,2, 34.50m, "https://www.kinguin.net/search?q=grand+theft+auto+v+enhanced+steam&platform=3&sort=Price_ASC&hideUnavailable=1"),
            (43,3, 31.90m, "https://www.cdkeys.com/grand-theft-auto-v-enhanced-edition-pc"),
            (43,5, 29.40m, "https://www.eneba.com/steam-grand-theft-auto-v-enhanced-edition-steam-key-pc-europe"),
            (43,6, 27.80m, "https://www.g2a.com/grand-theft-auto-v-p10000000788"),
            (43,7, 30.60m, "https://www.gamivo.com/product/grand-theft-auto-v-gta-5"),
            (43,8, 26.90m, "https://www.hrkgame.com/en/product/grand-theft-auto-v-enhanced"),
        };

        b.Entity<PriceRecord>().HasData(
            prices.Select(p => new PriceRecord
            {
                Id            = pid++,
                GameId        = p.gid,
                StoreId       = p.sid,
                CurrentPrice  = p.price,
                Currency      = "RON",
                AffiliateLink = p.link,
                LastUpdated   = d
            }).ToArray()
        );
    }
}
