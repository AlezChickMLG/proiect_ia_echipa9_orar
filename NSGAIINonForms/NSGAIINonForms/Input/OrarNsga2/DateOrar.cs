using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using NSGAIINonForms.Algorithm;

namespace OrarNsga2
{
    public class DateOrar
    {
        public List<string> Zile { get; private set; }

        public List<string> IntervaleOrare { get; private set; }

        // toate combinatiile Zi x IntervalOrar, in ordinea: Luni 08-10, Luni 10-12, ..., Vineri 18-20
        // indexul unui slot = indexZi * IntervaleOrare.Count + indexInterval
        [JsonIgnore]
        public List<Slot> Slots { get; private set; } = new();

        public List<int> AniStudiu { get; set; } = new();

        public List<string> Serii { get; set; } = new();

        public List<Grupa> Grupe { get; set; } = new();

        public List<Sala> Sali { get; set; } = new();

        public List<Profesor> Profesori { get; set; } = new();

        public List<Materie> Materii { get; set; } = new();

        public List<Activitate> Activitati { get; set; } = new();

        // Deserializatorul apeleaza acest constructor cu "zile" si "intervale_orare" din JSON,
        // deci Slots se pot construi aici (restul proprietatilor sunt setate dupa constructor).
        [JsonConstructor]
        public DateOrar(List<string>? zile, List<string>? intervaleOrare)
        {
            Zile = zile ?? new();
            IntervaleOrare = intervaleOrare ?? new();
            ConstruiesteSlots();
        }

        // numarul de gene dintr-un cromozom = numarul de activitati (gena i <-> Activitati[i])
        public int ProblemSize()
        {
            return Activitati.Count;
        }

        // Numarul de ferestre dintr-o lista de sloturi ocupate de O SINGURA entitate (semigrupa sau profesor)
        // intr-O SINGURA saptamana (para sau impara).
        // Pentru fiecare zi: ferestre = (ultimul interval ocupat - primul interval ocupat + 1) - nr intervale ocupate.
        // Slot.Zi si Slot.IntervalOrar sunt text: zilele se grupeaza dupa nume, iar ordinea intervalelor
        // se ia din pozitia lor in IntervaleOrare (nu din ordinea alfabetica a textului).
        public int NumaraFerestre(List<Slot> slots)
        {
            int ferestre = 0;

            foreach (var zi in slots.GroupBy(s => s.Zi))
            {
                // intervale distincte: daca doua activitati sunt in acelasi slot (conflict),
                // intervalul se numara o singura data, altfel rezultatul ar putea iesi negativ
                List<int> intervale = zi
                    .Select(s => IntervaleOrare.IndexOf(s.IntervalOrar))
                    .Distinct()
                    .ToList();

                if (intervale.Contains(-1))
                    throw new ArgumentException($"Interval orar necunoscut in ziua {zi.Key}.");

                int prima = intervale.Min();
                int ultima = intervale.Max();

                ferestre += (ultima - prima + 1) - intervale.Count;
            }

            return ferestre;
        }

        // ---------- valori aleatoare pentru gene ----------

        private static readonly Random _random = Random.Shared;

        // salile grupate dupa tip ("curs", "seminar", "laborator"); construit la prima utilizare,
        // pentru ca Sali e completata de deserializator abia dupa constructor
        private Dictionary<string, List<Sala>>? _saliPeTip;

        public Slot SlotRandom()
        {
            return Slots[_random.Next(Slots.Count)];
        }

        // activitate saptamanala -> "saptamanal"; activitate din 2 in 2 saptamani -> "par" sau "impar" la intamplare
        public string FrecventaRandom(int activityIndex)
        {
            Activitate activitate = Activitati[activityIndex];

            if (activitate.Frecventa == "saptamanal")
                return "saptamanal";

            return _random.Next(2) == 0 ? "par" : "impar";
        }

        // o sala aleasa la intamplare dintre salile cu acelasi tip ca activitatea
        public Sala SalaRandom(int activityIndex)
        {
            Activitate activitate = Activitati[activityIndex];

            _saliPeTip ??= Sali
                .GroupBy(s => s.Tip)
                .ToDictionary(g => g.Key, g => g.ToList());

            if (!_saliPeTip.TryGetValue(activitate.Tip, out List<Sala>? sali) || sali.Count == 0)
                throw new InvalidOperationException(
                    $"Nu exista nicio sala de tip '{activitate.Tip}' pentru activitatea {activitate.Id}.");

            return sali[_random.Next(sali.Count)];
        }

        private void ConstruiesteSlots()
        {
            Slots = new List<Slot>(Zile.Count * IntervaleOrare.Count);

            foreach (string zi in Zile)
            {
                foreach (string interval in IntervaleOrare)
                {
                    Slots.Add(new Slot { Zi = zi, IntervalOrar = interval });
                }
            }
        }

        public List<Activitate> GetActivitiesOfSemiGroup(string semiGroup)
        {
            return this.Activitati.Where(activity =>
                activity.Participanti.Contains(semiGroup)
            ).ToList();
        }

        public List<string> GetSemigroups()
        {
            return this.Grupe.SelectMany(group => group.Semigrupe).ToList();
        }

        public int GetIndexOfActivity(Activitate activitate)
        {
            return this.Activitati.IndexOf(activitate);
        }

        public static DateOrar IncarcaDinFisier(string caleFisier)
        {
            string json = File.ReadAllText(caleFisier);
            var options = new JsonSerializerOptions
            {
                // cheile din JSON sunt snake_case (ex. "intervale_orare", "an_studiu")
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
                PropertyNameCaseInsensitive = true
            };

            return JsonSerializer.Deserialize<DateOrar>(json, options)
                   ?? throw new InvalidOperationException("Fișierul JSON nu a putut fi deserializat.");
        }
    }
}