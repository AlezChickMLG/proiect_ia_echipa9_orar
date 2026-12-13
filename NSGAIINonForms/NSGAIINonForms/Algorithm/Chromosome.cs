using OrarNsga2;
using System;
using System.Collections.Generic;
using System.Text;

namespace NSGAIINonForms.Algorithm
{
    public class Chromosome
    {
        public List<Gene> Genes { get; set; }

        public int NoOfGenes { get; set; } = 0;

        public (double StudentObjective, double Teacherobjective) Fitness { get; set; } = (0, 0);

        private DateOrar? DateOrar { get; set; } = null;

        public int NoOfConflicts { get; set; } = 0;

        private int PenalizingFactor { get; set; } = 1000;

        public int Rank { get; set; } = -1;

        public double CrowdingDistance { get; set; } = -1;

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

        public void Evaluate(DateOrar date)
        {
            // Room conflicts
            int noOfRoomConflicts = date.Sali.Sum(sala => CalculateRoomConflicts(date, sala));

            (int noOfStudentWindows, int noOfStudentConflicts) = date.GetSemigroups()
                .Aggregate((0, 0), (acc, semigroup) =>
                    {
                        var result = CalculateEntityWindowAndConflicts(date, activityIndex => date.Activitati[activityIndex].Participanti.Contains(semigroup));
                        return (acc.Item1 + result.Item1, acc.Item2 + result.Item2);
                    }
                );

            (int noOfTeacherWindows, int noOfTeacherConflicts) = date.Profesori
                .Aggregate((0, 0), (acc, teacher) =>
                    {
                        var result = CalculateEntityWindowAndConflicts(date, activityIndex => date.Activitati[activityIndex].Profesor == teacher.Id);
                        return (acc.Item1 + result.Item1, acc.Item2 + result.Item2);
                    }
                );

            // Penalize the conflicts
            this.NoOfConflicts = noOfStudentConflicts + noOfTeacherConflicts + noOfRoomConflicts;
            this.Fitness = (noOfStudentWindows + PenalizingFactor * NoOfConflicts, noOfTeacherWindows + PenalizingFactor * NoOfConflicts);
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

        private (int, int) CalculateEntityWindowAndConflicts(DateOrar date, Func<int, bool> participationCondition)
        {
            int totalFitness = 0;
            int totalConflicts = 0;
            foreach (string frequency in new[] { "par", "impar" })
            {
                List<Slot> slots = Enumerable.Range(0, this.Genes.Count())
                    .Where(participationCondition)
                    .Where(index => Genes[index].Frecventa == "saptamanal" || Genes[index].Frecventa == frequency)
                    .Select(index => Genes[index].Slot)
                    .ToList();

                totalFitness += date.NumaraFerestre(slots);
                totalConflicts += CalculateSlotsConflicts(slots);
            }

            return (totalFitness, totalConflicts);
        }

        public void AssignStudentObjective(double studentObjective)
        {
            Fitness = (studentObjective, Fitness.Teacherobjective);
        }

        public void AssignTeacherObjective(double teacherObjective)
        {
            Fitness = (Fitness.StudentObjective, teacherObjective);
        }
    }
}   