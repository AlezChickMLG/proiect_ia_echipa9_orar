using OrarNsga2;
using System;
using System.Collections.Generic;
using System.Text;

namespace NSGAIINonForms.Algorithm
{
    public class Operations
    {
        public double CrossoverProbability { get; set; }

        public double MutationProbability { get; set; }

        public int PopulationSize { get; set; }

        public int ProblemSize { get; set; }

        private Random _rand { get; set; } = new();
        
        public Operations(double crossoverProbability, double mutationProbability, int populationSize, int problemSize)
        {
            CrossoverProbability = crossoverProbability;
            MutationProbability = mutationProbability;
            PopulationSize = populationSize;
            ProblemSize = problemSize;
        }

        public void CrowdingDistanceAssignment(Population front)
        {
            front.Chromosomes.ForEach(chromosome => chromosome.CrowdingDistance = 0);
            AssignStudentCrowdingDistance(front.Chromosomes);
            AssignTeacherCrowdingDistance(front.Chromosomes);
        }

        public Population CrossoverAndMutation(DateOrar dateOrar, Population parents)
        {
            Population crossed = Crossover(dateOrar, parents, CrossoverProbability);
            return Mutation(dateOrar, crossed, MutationProbability);
        }

        // Doua puncte de taietura generate random pentru fiecare pereche de cromozomi
        private Population Crossover(DateOrar dateOrar, Population parents, double crossoverProbability)
        {
            Population children = new Population(dateOrar, PopulationSize, ProblemSize);

            for (int index = 0; index < parents.Chromosomes.Count(); index = index + 2)
            {
                if (_rand.NextDouble() < crossoverProbability)
                {
                    int firstKIndex = _rand.Next(ProblemSize + 1);
                    int secondKIndex = _rand.Next(ProblemSize + 1);

                    while (secondKIndex == firstKIndex)
                    {
                        secondKIndex = _rand.Next(ProblemSize + 1);
                    }

                    if (firstKIndex > secondKIndex)
                        (firstKIndex, secondKIndex) = (secondKIndex, firstKIndex);

                    Chromosome firstChild = new Chromosome(parents.Chromosomes[index]);
                    Chromosome secondChild = new Chromosome(parents.Chromosomes[index + 1]);
                    for (int geneIndex = firstKIndex; geneIndex < secondKIndex; geneIndex++)
                    {
                        Gene auxGene = firstChild.Genes[geneIndex];
                        firstChild.Genes[geneIndex] = secondChild.Genes[geneIndex];
                        secondChild.Genes[geneIndex] = auxGene;
                    }

                    children.Chromosomes.Add(firstChild);
                    children.Chromosomes.Add(secondChild);
                }

                else
                {
                    children.Chromosomes.Add(new Chromosome(parents.Chromosomes[index]));
                    children.Chromosomes.Add(new Chromosome(parents.Chromosomes[index + 1]));
                }
            }

            return children;
        }

        private Population Mutation(DateOrar dateOrar, Population parents, double mutationProbability)
        {
            Population mutated = new Population(dateOrar, PopulationSize, ProblemSize);

            for (int index = 0; index < parents.Chromosomes.Count(); index++)
            {
                Chromosome chromosome = parents.Chromosomes[index];
                for (int geneIndex = 0; geneIndex < chromosome.Genes.Count(); geneIndex++)
                {
                    if (_rand.NextDouble() < mutationProbability)
                    {
                        chromosome.Genes[geneIndex] = new Gene(dateOrar, geneIndex);
                    }
                }

                mutated.Chromosomes.Add(chromosome);
            }

            return mutated;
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
