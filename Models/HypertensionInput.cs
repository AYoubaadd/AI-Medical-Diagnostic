using System.ComponentModel.DataAnnotations;

namespace Agent_AI_Medical.Models
{
    public class HypertensionInput
    {
            public float Sexe { get; set; } 

            public float Age { get; set; }

            public float CurrentSmoker { get; set; } 

            public float? CigsPerDay { get; set; }

            public float? BPMeds { get; set; } 


            public float? Diabetes { get; set; }

            public float? TotChol { get; set; }

            public float? SysBP { get; set; }

            public float? DiaBP { get; set; }
            public float? BMI { get; set; }

            public int? HeartRate { get; set; }

            public float? Glucose { get; set; }
        }
}
