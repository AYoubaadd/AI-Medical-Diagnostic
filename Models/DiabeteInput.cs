using System.ComponentModel.DataAnnotations;

namespace Agent_AI_Medical.Models
{
    public class DiabeteInput
    {
        [Required]
        [Display(Name = "Hypertension (HighBP)")]
        public int HighBP { get; set; } // 1 = Oui, 0 = Non

        [Required]
        [Display(Name = "Cholestérol élevé (HighChol)")]
        public int HighChol { get; set; } // 1 = Oui, 0 = Non

        [Required]
        [Display(Name = "Contrôle du cholestérol (CholCheck)")]
        public int CholCheck { get; set; } // 1 = Oui, 0 = Non

        [Required]
        [Display(Name = "Indice de masse corporelle (BMI)")]
        public float BMI { get; set; }

        [Required]
        [Display(Name = "Fumeur (Smoker)")]
        public int Smoker { get; set; } // 1 = Oui, 0 = Non

        [Required]
        [Display(Name = "Antécédents d'AVC (Stroke)")]
        public int Stroke { get; set; } // 1 = Oui, 0 = Non

        [Required]
        [Display(Name = "Maladie cardiaque ou infarctus")]
        public int HeartDiseaseorAttack { get; set; } // 1 = Oui, 0 = Non

        [Required]
        [Display(Name = "Activité physique régulière")]
        public int PhysActivity { get; set; } // 1 = Oui, 0 = Non

        [Required]
        [Display(Name = "Consommation de fruits")]
        public int Fruits { get; set; } // 1 = Oui, 0 = Non

        [Required]
        [Display(Name = "Consommation de légumes")]
        public int Veggies { get; set; } // 1 = Oui, 0 = Non

        [Required]
        [Display(Name = "Consommation d'alcool élevée")]
        public int HvyAlcoholConsump { get; set; } // 1 = Oui, 0 = Non

        [Required]
        [Display(Name = "Accès à des soins de santé")]
        public int AnyHealthcare { get; set; } // 1 = Oui, 0 = Non

        [Required]
        [Display(Name = "Pas de médecin à cause du coût")]
        public int NoDocbcCost { get; set; } // 1 = Oui, 0 = Non

        [Required]
        [Display(Name = "État de santé général (1=Excellent, 5=Mauvais)")]
        public int GenHlth { get; set; }

        [Required]
        [Display(Name = "Santé mentale (jours de mauvaise santé)")]
        public int MentHlth { get; set; }

        [Required]
        [Display(Name = "Santé physique (jours de mauvaise santé)")]
        public int PhysHlth { get; set; }

        [Required]
        [Display(Name = "Difficulté à marcher")]
        public int DiffWalk { get; set; } // 1 = Oui, 0 = Non

        [Required]
        [Display(Name = "Sexe (1=Homme, 0=Femme)")]
        public int Sex { get; set; }

        [Required]
        [Display(Name = "Tranche d'âge")]
        public int Age { get; set; }

        [Required]
        [Display(Name = "Niveau d'éducation")]
        public int Education { get; set; }

        [Required]
        [Display(Name = "Revenu")]
        public float Income { get; set; }
    }
}
