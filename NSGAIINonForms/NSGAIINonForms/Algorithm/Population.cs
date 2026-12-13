using OrarNsga2;
using System;
using System.Collections.Generic;
using System.Text;
using static System.Net.Mime.MediaTypeNames;

namespace NSGAIINonForms.Algorithm
{
    public class Population
    {
        public int PopulationSize { get; set; }

        public Chromosome[] Chromosomes { get; set; }

        // datele sunt incarcate o singura data (in Program) si primite aici
        public DateOrar DateOrar { get; set; }

        private Random _rand { get; set; } = new();

        // populatie initiala: populationSize cromozomi aleatori, fiecare cu ProblemSize gene
        public Population(DateOrar dateOrar, int populationSize)
        {
            DateOrar = dateOrar;
            PopulationSize = populationSize;
            Chromosomes = new Chromosome[populationSize];

            for (int chromosomeIndex = 0; chromosomeIndex < populationSize; chromosomeIndex++)
            {
                Chromosomes[chromosomeIndex] = new Chromosome(DateOrar, DateOrar.ProblemSize());
            }
        }

        // populatie din cromozomi existenti (ex. copiii sau parintii selectati)
        public Population(DateOrar dateOrar, Chromosome[] chromosomes, int populationSize)
        {
            DateOrar = dateOrar;
            PopulationSize = populationSize;
            Chromosomes = new Chromosome[populationSize];
                
            for (int i = 0; i < populationSize; i++)
            {
                Chromosomes[i] = chromosomes[i];
            }
        }

        public void Evaluate()
        {
            foreach (Chromosome chromosome in Chromosomes)
            {
                chromosome.Evaluate(DateOrar);
            }
        }

        public List<Chromosome> SelectParentsByRank()
        {
            List<Chromosome> parents = new();

            for (int index = 0; index < PopulationSize; index++)
            {
                Chromosome firstChromosome = Chromosomes[_rand.Next(Chromosomes.Count())];
                Chromosome secondChromosome = Chromosomes[_rand.Next(Chromosomes.Count())];
                Chromosome chromosomeToAdd;

                while (secondChromosome == firstChromosome)
                {
                    secondChromosome = Chromosomes[_rand.Next(Chromosomes.Count())];
                }

                if (firstChromosome.Rank != secondChromosome.Rank)
                    chromosomeToAdd = firstChromosome.Rank < secondChromosome.Rank ? firstChromosome : secondChromosome;

                else if (firstChromosome.CrowdingDistance != secondChromosome.CrowdingDistance)
                    chromosomeToAdd = firstChromosome.CrowdingDistance > secondChromosome.CrowdingDistance ? firstChromosome : secondChromosome;

                else
                    chromosomeToAdd = firstChromosome;

                parents.Add(chromosomeToAdd);
            }

            return parents;
        }

        public List<List<Chromosome>> FastNonDominatedSort()
        {
            List<List<Chromosome>> fronts = new();
            List<Chromosome> firstFront = new();

            // The number of chromosomes each chromosome dominates
            List<List<int>> inferiorChromosomesOfChromosome = new();

            // The number of chromosomes who dominate the specific chromosome
            List<int> superiorChromosomesOfChromosome = Enumerable.Repeat(0, Chromosomes.Length).ToList();
            
            // Initial calculation
            for (int chromosomeIndex = 0; chromosomeIndex < Chromosomes.Length; chromosomeIndex++)
            {
                List<int> inferiorChromosomes = new();

                Chromosome chromosome = Chromosomes[chromosomeIndex];
                for (int subChromosomeIndex = 0; subChromosomeIndex < Chromosomes.Length; subChromosomeIndex++)
                {
                    Chromosome subChromosome = Chromosomes[subChromosomeIndex];

                    // If the chromosome dominates another chromosome
                    if (chromosome.Dominates(subChromosome))
                    {
                        inferiorChromosomes.Add(subChromosomeIndex);
                    }

                    // If the subchromosome dominates the chromosome
                    else if (subChromosome.Dominates(chromosome))
                    {
                        superiorChromosomesOfChromosome[chromosomeIndex]++;
                    }
                }

                // Updating the inferior chromosomes list
                inferiorChromosomesOfChromosome.Add(inferiorChromosomes);

                // If no chromosome dominates the chromosome
                if (superiorChromosomesOfChromosome[chromosomeIndex] == 0)
                {
                    chromosome.Rank = 1;
                    firstFront.Add(chromosome);
                }
            }

            fronts.Add(firstFront);

            int rankIndex = 1;
            bool isFrontPopulated = true;

            while (isFrontPopulated)
            {
                List<Chromosome> currentFront = new();
                List<Chromosome> previousFront = fronts[rankIndex - 1];

                foreach (Chromosome chromosome in previousFront)
                {
                    int chromosomeIndex = Chromosomes.IndexOf(chromosome);
                    List<int> inferiorChromosomes = inferiorChromosomesOfChromosome[chromosomeIndex];
                    foreach (int inferiorChromosomeIndex in inferiorChromosomes)
                    {
                        superiorChromosomesOfChromosome[inferiorChromosomeIndex]--;
                        
                        // Check to see if the chromosome has no superior chromosomes not assigned to a front
                        if (superiorChromosomesOfChromosome[inferiorChromosomeIndex] == 0)
                        {
                            // Add its rank
                            Chromosomes[inferiorChromosomeIndex].Rank = rankIndex + 1;

                            // Added it to the new front
                            currentFront.Add(Chromosomes[inferiorChromosomeIndex]);
                        }
                    }
                }

                rankIndex++;
                if (currentFront.Count() > 0)
                {
                    fronts.Add(currentFront);
                }

                else
                {
                    isFrontPopulated = false;
                }
            }

            return fronts;
        }

        public void CrowdingDistanceAssignment(List<Chromosome> front)
        {
            front.ForEach(chromosome => chromosome.CrowdingDistance = 0);
            AssignStudentCrowdingDistance(front);
            AssignTeacherCrowdingDistance(front);
        }

        private void AssignStudentCrowdingDistance(List<Chromosome> front)
        {
            List<Chromosome> sortedByStudentObjective = front.
                OrderBy(chromosome =>
                    chromosome.Fitness.StudentObjective
                )
                .ToList();

            sortedByStudentObjective.First().CrowdingDistance = double.PositiveInfinity;
            sortedByStudentObjective.Last().CrowdingDistance = double.PositiveInfinity;

            double maxStudentFitness = sortedByStudentObjective.Last().Fitness.StudentObjective;
            double minStudentFitness = sortedByStudentObjective.First().Fitness.StudentObjective;

            if (maxStudentFitness != minStudentFitness)
            {
                for (int index = 1; index < sortedByStudentObjective.Count() - 1; index++)
                {
                    sortedByStudentObjective[index].CrowdingDistance += (sortedByStudentObjective[index + 1].Fitness.StudentObjective 
                        - sortedByStudentObjective[index - 1].Fitness.StudentObjective)
                        / (maxStudentFitness - minStudentFitness);
                }
            }
        }

        private void AssignTeacherCrowdingDistance(List<Chromosome> front)
        {
            List<Chromosome> sortedByTeacherObjective = front.
                OrderBy(chromosome =>
                    chromosome.Fitness.Teacherobjective
                )
                .ToList();

            sortedByTeacherObjective.First().CrowdingDistance = double.PositiveInfinity;
            sortedByTeacherObjective.Last().CrowdingDistance = double.PositiveInfinity;

            double maxTeacherFitness = sortedByTeacherObjective.Last().Fitness.Teacherobjective;
            double minTeacherFitness = sortedByTeacherObjective.First().Fitness.Teacherobjective;

            if (maxTeacherFitness != minTeacherFitness)
            {
                for (int index = 1; index < sortedByTeacherObjective.Count() - 1; index++)
                {
                    sortedByTeacherObjective[index].CrowdingDistance += (sortedByTeacherObjective[index + 1].Fitness.Teacherobjective
                        - sortedByTeacherObjective[index - 1].Fitness.Teacherobjective)
                        / (maxTeacherFitness - minTeacherFitness);
                }
            }
        }
    }
}
