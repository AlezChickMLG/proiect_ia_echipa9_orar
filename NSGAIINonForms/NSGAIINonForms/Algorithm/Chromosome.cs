using OrarNsga2;
using System;
using System.Collections.Generic;
using System.Text;

namespace NSGAIINonForms.Algorithm
{
    public class Chromosome
    {
        public List<Gene> Genes { get; set; }

        // Echivalent cu ProblemSize
        public int NoOfGenes { get; set; } = 0;

        // Cele doua obiective contradictorii
        public (double StudentObjective, double Teacherobjective) Fitness { get; set; } = (0, 0);

        // Clasa care se ocupa de incarcarea datelor din json
        private DateOrar? DateOrar { get; set; } = null;

        public int NoOfConflicts { get; set; } = 0;

        // Factorul de penalizare al conflictelor 
        private int PenalizingFactor { get; set; } = 1000;

        // Frontul din care apartine cromozomul
        public int Rank { get; set; } = -1;

        public double CrowdingDistance { get; set; } = -1;

        // Factorul de penalizare al zilelor
        private double dayPenalizingFactor { get; set; } = 0.1;

        // Factorul de penalizare al orelor
        private double hourPenalizingFactor { get; set; } = 0.5;

        // Factorul de penalizare al ferestrelor
        private double windowPenalizationFactor { get; set; } = 3;

        // Copiaza genele (obiecte Gene noi), astfel incat modificarea unei gene din acest cromozom
        // (ex. la mutatie) sa nu modifice si cromozomul/parintele din care provine.
        public Chromosome(List<Gene> genes, int noOfGenes)
        {
            NoOfGenes = noOfGenes;
            Genes = new();
            for (int i = 0; i < noOfGenes; i++)
            {
                Genes.Add(new Gene(genes[i]));
            }
        }

        public Chromosome(Chromosome c)
        {
            NoOfGenes = c.NoOfGenes;
            Genes = new();

            Fitness = c.Fitness;
            NoOfConflicts = c.NoOfConflicts;
            PenalizingFactor = c.PenalizingFactor;
            Rank = c.Rank;
            CrowdingDistance = c.CrowdingDistance;

            for (int i = 0; i < NoOfGenes; i++)
            {
                Genes.Add(new Gene(c.Genes[i]));
            }
        }

        // generarea random a unui cromozom
        public Chromosome(DateOrar dateOrar, int noOfGenes)
        {
            DateOrar = dateOrar;
            NoOfGenes = noOfGenes;
            Genes = new();
            for (int activityIndex = 0; activityIndex < noOfGenes; activityIndex++)
            {
                Genes.Add(new Gene(DateOrar, activityIndex));
            }
        }

        // generarea random a genelor cu toate activitatile 
        public Chromosome(DateOrar dateOrar)
        {
            DateOrar = dateOrar;
            NoOfGenes = dateOrar.ProblemSize();
            Genes = new();
            for (int activityIndex = 0; activityIndex < NoOfGenes; activityIndex++)
            {
                Genes.Add(new Gene(DateOrar, activityIndex));
            }
        }

        public bool Dominates(Chromosome chromosome)
        {
            return this.Fitness.StudentObjective <= chromosome.Fitness.StudentObjective &&
                this.Fitness.Teacherobjective <= chromosome.Fitness.Teacherobjective &&

                (this.Fitness.StudentObjective < chromosome.Fitness.StudentObjective ||
                this.Fitness.Teacherobjective < chromosome.Fitness.Teacherobjective);
        }

        // Evaluarea functiei de adaptare
        // Contine cele doua obiective contradictorii: numarul de ferestre ale studentilor si numarul de ferestre ale profesorilo
        public void Evaluate(DateOrar date)
        {
            // Room conflicts
            int noOfRoomConflicts = date.Sali.Sum(sala => CalculateRoomConflicts(date, sala));

            (double noOfStudentWindows, int noOfStudentConflicts) = date.GetSemigroups()
                .Aggregate((0.0, 0), (acc, semigroup) =>
                    {
                        var result = CalculateEntityWindowAndConflicts(date, activityIndex => date.Activitati[activityIndex].Participanti.Contains(semigroup));
                        return (acc.Item1 + result.Item1, acc.Item2 + result.Item2);
                    }
                );

            (double noOfTeacherWindows, int noOfTeacherConflicts) = date.Profesori
                .Aggregate((0.0, 0), (acc, teacher) =>
                {
                    var result = CalculateEntityWindowAndConflicts(date, activityIndex => date.Activitati[activityIndex].Profesor == teacher.Id);
                    return (acc.Item1 + result.Item1, acc.Item2 + result.Item2);
                }
                );

            // Penalize the conflicts
            this.NoOfConflicts = noOfStudentConflicts + noOfTeacherConflicts + noOfRoomConflicts;
            this.Fitness = (noOfStudentWindows + PenalizingFactor * NoOfConflicts, noOfTeacherWindows + PenalizingFactor * NoOfConflicts);
        }

        private (int, int) CalculateEntityDaysAndConflicts(DateOrar date, Func<int, bool> participationCondition)
        {
            int totalDays = 0;
            int totalConflicts = 0;

            foreach (string frequency in new[] { "par", "impar" })
            {
                List<Slot> slots = Enumerable.Range(0, this.Genes.Count)
                    .Where(participationCondition)
                    .Where(index => "saptamanal" == Genes[index].Frecventa || frequency == Genes[index].Frecventa)
                    .Select(index => this.Genes[index].Slot)
                    .ToList();

                totalDays += slots.Select(slot => slot.Zi).Distinct().Count();
                totalConflicts += CalculateSlotsConflicts(slots);
            }

            return (totalDays, totalConflicts);
        }

        private int CalculateSlotsConflicts(List<Slot> slots)
        {
            // For either a semigroup or teacher, calculate the number of conflicting slots
            return slots.Count() - slots.DistinctBy(slot => (slot.Zi, slot.IntervalOrar)).Count();
        }

        private int CalculateRoomConflicts(DateOrar date, Sala sala)
        {
            int noOfConflicts = 0;
            foreach (string frequency in new[] { "par", "impar"})
            {
                List<Slot> slots = Enumerable.Range(0, this.Genes.Count())
                    .Where(index => this.Genes[index].Sala.Id == sala.Id)
                    .Where(index => this.Genes[index].Frecventa == "saptamanal" || this.Genes[index].Frecventa == frequency)
                    .Select(index => this.Genes[index].Slot)
                    .ToList();

                noOfConflicts += CalculateSlotsConflicts(slots);
            }

            return noOfConflicts;
        }

        // Calculeaza numarul de ferestre si de conflicte de activitati ale unei grupari (semigrupe sau profesori) in functie de o conditie de participare
        private (double, int) CalculateEntityWindowAndConflicts(DateOrar date, Func<int, bool> participationCondition)
        {
            double totalFitness = 0;
            int totalConflicts = 0;
            foreach (string frequency in new[] { "par", "impar" })
            {
                List<Slot> slots = Enumerable.Range(0, this.Genes.Count())
                    .Where(participationCondition)
                    .Where(index => Genes[index].Frecventa == "saptamanal" || Genes[index].Frecventa == frequency)
                    .Select(index => Genes[index].Slot)
                    .ToList();

                totalFitness += CountWindows(date, slots);
                totalConflicts += CalculateSlotsConflicts(slots);
            }

            return (totalFitness, totalConflicts);
        }

        // Numarul de ferestre dintr-o lista de sloturi ocupate de o singura entitate (semigrupa sau profesor)
        // Pentru fiecare zi: ferestre = (ultimul interval ocupat - primul interval ocupat + 1) - nr intervale ocupate.
        // Slot.Zi si Slot.IntervalOrar sunt text: zilele se grupeaza dupa nume, iar ordinea intervalelor
        // se ia din pozitia lor in IntervaleOrare (nu din ordinea alfabetica a textului).
        // se ia in considerare si un factor de penalizare pentru zile: luni cea mai buna, vineri cea mai rea
        public double CountWindows(DateOrar dateOrar, List<Slot> slots)
        {
            double ferestre = 0;

            foreach (var zi in slots.GroupBy(s => s.Zi))
            {
                // intervale distincte: daca doua activitati sunt in acelasi slot (conflict),
                // intervalul se numara o singura data, altfel rezultatul ar putea iesi negativ
                List<int> intervale = zi
                    .Select(s => dateOrar.IntervaleOrare.IndexOf(s.IntervalOrar))
                    .Distinct()
                    .ToList();

                if (intervale.Contains(-1))
                    throw new ArgumentException($"Interval orar necunoscut in ziua {zi.Key}.");

                int prima = intervale.Min();
                int ultima = intervale.Max();

                ferestre += ((ultima - prima + 1) - intervale.Count) * windowPenalizationFactor
                    + 1
                    + intervale.Sum(indexOfInterval => getPenalizationOfHour(dateOrar, indexOfInterval)) // penalizare pe ore
                    + dayPenalizingFactor * dateOrar.Zile.IndexOf(zi.Key); // penalizare pe zi
            }

            return ferestre;
        }

        private double getPenalizationOfHour(DateOrar dateOrar, int indexOfInterval) 
        {
            return dateOrar.HourPenalizationValues[indexOfInterval] * hourPenalizingFactor;
        }

        // Afiseaza orarul codificat de cromozom, grupat pe ani de studiu;
        // in fiecare an, activitatile sunt in ordine cronologica (zi, apoi interval).
        public void Print(DateOrar date)
        {
            Console.WriteLine($"Fitness: studenti = {Fitness.StudentObjective}, profesori = {Fitness.Teacherobjective}, conflicte = {NoOfConflicts}");

            var activitiesByYear = Enumerable.Range(0, Genes.Count)
                .GroupBy(index => date.Activitati[index].AnStudiu)
                .OrderBy(group => group.Key);

            foreach (var year in activitiesByYear)
            {
                Console.WriteLine();
                Console.WriteLine($"=== Anul {year.Key} ({year.Count()} activitati) ===");
                Console.WriteLine($"{"Zi",-8} | {"Interval",-11} | {"Frecventa",-10} | {"Activitate",-10} | {"Materie",-8} | {"Tip",-9} | {"Profesor",-8} | {"Participanti",-12} | {"Sala",-12}");
                Console.WriteLine(new string('-', 115));

                IEnumerable<int> ordered = year
                    .OrderBy(index => date.Zile.IndexOf(Genes[index].Slot.Zi))
                    .ThenBy(index => date.IntervaleOrare.IndexOf(Genes[index].Slot.IntervalOrar));

                foreach (int index in ordered)
                {
                    Activitate activity = date.Activitati[index];
                    Gene gene = Genes[index];

                    // cursurile au toata seria (6 semigrupe): afisam seria in loc de lista completa
                    string participants = activity.Participanti.Count > 2
                        ? $"seria {activity.AnStudiu}{activity.Serie}"
                        : string.Join(",", activity.Participanti);

                    Console.WriteLine($"{gene.Slot.Zi,-8} | {gene.Slot.IntervalOrar,-11} | {gene.Frecventa,-10} | {activity.Id,-10} | {activity.Materie,-8} | {activity.Tip,-9} | {activity.Profesor,-8} | {participants,-12} | {gene.Sala.Id,-12}");
                }
            }
        }
    }
}   