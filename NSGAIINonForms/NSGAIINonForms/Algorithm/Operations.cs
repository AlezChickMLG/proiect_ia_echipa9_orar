using OrarNsga2;
using System;
using System.Collections.Generic;
using System.Text;

namespace NSGAIINonForms.Algorithm
{
    public class Operations
    {
        private Random _rand { get; set; } = new();
        
        public void CrowdingDistanceAssignment(List<Chromosome> front)
        {
            front.ForEach(chromosome => chromosome.CrowdingDistance = 0);
            AssignStudentCrowdingDistance(front);
            AssignTeacherCrowdingDistance(front);
        }

        public List<Chromosome> CrossoverAndMutation(DateOrar dateOrar, List<Chromosome> parents, double crossoverProbability, double mutationProbability, int problemSize)
        {
            var crossed = Crossover(parents, crossoverProbability, problemSize);
            return Mutation(dateOrar, crossed, mutationProbability);
        }

        // Doua puncte de taietura generate random pentru fiecare pereche de cromozomi
        private List<Chromosome> Crossover(List<Chromosome> parents, double crossoverProbability, int problemSize)
        {
            List<Chromosome> children = new();
            for (int index = 0; index < parents.Count(); index = index + 2)
            {
                if (_rand.NextDouble() < crossoverProbability)
                {
                    int firstKIndex = _rand.Next(problemSize + 1);
                    int secondKIndex = _rand.Next(problemSize + 1);

                    while (secondKIndex == firstKIndex)
                    {
                        secondKIndex = _rand.Next(problemSize + 1);
                    }

                    if (firstKIndex > secondKIndex)
                        (firstKIndex, secondKIndex) = (secondKIndex, firstKIndex);

                    Chromosome firstChild = new Chromosome(parents[index]);
                    Chromosome secondChild = new Chromosome(parents[index + 1]);
                    for (int geneIndex = firstKIndex; geneIndex < secondKIndex; geneIndex++)
                    {
                        Gene auxGene = firstChild.Genes[geneIndex];
                        firstChild.Genes[geneIndex] = secondChild.Genes[geneIndex];
                        secondChild.Genes[geneIndex] = auxGene;
                    }

                    children.Add(firstChild);
                    children.Add(secondChild);
                }

                else
                {
                    children.Add(new Chromosome(parents[index]));
                    children.Add(new Chromosome(parents[index + 1]));
                }
            }

            return children;
        }

        private List<Chromosome> Mutation(DateOrar dateOrar, List<Chromosome> parents, double mutationProbability)
        {
            List<Chromosome> mutated = new();

            for (int index = 0; index < parents.Count(); index++)
            {
                Chromosome chromosome = parents[index];
                for (int geneIndex = 0; geneIndex < chromosome.Genes.Length; geneIndex++)
                {
                    if (_rand.NextDouble() < mutationProbability)
                    {
                        chromosome.Genes[geneIndex] = new Gene(dateOrar, geneIndex);
                    }
                }

                mutated.Add(chromosome);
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
