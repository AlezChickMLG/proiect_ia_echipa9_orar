using OrarNsga2;
using System;
using System.Collections.Generic;
using System.Text;

namespace NSGAIINonForms.Algorithm
{
    public class Gene
    {
        public Slot Slot { get; set; } = new();

        // Ori e saptamanal, ori e par / impar
        public string Frecventa { get; set; } = String.Empty;

        public Sala Sala { get; set; } = new();

        public Gene(Slot slot, string frecventa, Sala sala)
        {
            Slot = slot;
            Frecventa = frecventa;
            Sala = sala;
        }

        // gena aleatoare valida pentru activitatea Activitati[activityIndex]
        public Gene(DateOrar dateOrar, int activityIndex)
        {
            Slot = dateOrar.SlotRandom();
            Frecventa = dateOrar.FrecventaRandom(activityIndex);
            Sala = dateOrar.SalaRandom(activityIndex);
        }

        // copie a unei gene (obiect Gene nou, cu aceleasi valori)
        public Gene(Gene other)
            : this(other.Slot, other.Frecventa, other.Sala)
        { }
    }
}
