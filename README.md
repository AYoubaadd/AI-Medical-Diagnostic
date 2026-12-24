# AI Medical Diagnostic

Application web ASP.NET Core MVC permettant d'obtenir des **estimations de risque médicales** à partir de données cliniques, d'images médicales ou de documents.

Les prédictions sont réalisées localement avec des modèles ONNX. L'application propose aussi l'authentification des utilisateurs, un diagnostic général multi-maladies et l'extraction automatique de certaines informations depuis un document.

> **Avertissement :** ce projet est un outil de démonstration et d'apprentissage. Il ne remplace ni un diagnostic médical, ni l'avis d'un professionnel de santé. Ne l'utilisez pas pour prendre une décision médicale seule.

## Fonctionnalités

- Diagnostic dédié pour :
  - maladie cardiaque
  - maladie thyroïdienne
  - dépression
  - diabète
  - cancer du poumon
  - Alzheimer
  - tuberculose
  - hépatite C
  - hypertension
- Diagnostic général regroupant plusieurs analyses dans une seule interface.
- Analyse d'images médicales pour Alzheimer et tuberculose.
- Import de PDF ou d'images pour préremplir le formulaire de dépression grâce à l'extraction de texte.
- Authentification et gestion de compte avec ASP.NET Core Identity.
- Affichage des probabilités de chaque classe prédite.

## Technologies

- [.NET 8](https://dotnet.microsoft.com/) / ASP.NET Core MVC
- Razor Pages et Bootstrap
- ASP.NET Core Identity
- Entity Framework Core avec SQL Server
- ONNX Runtime pour l'inférence
- Tesseract pour l'OCR
- iTextSharp pour la lecture de PDF
- ImageSharp pour le traitement des images

## Prérequis

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Une instance SQL Server accessible depuis la machine
- Une installation compatible avec les bibliothèques natives de Tesseract si la fonctionnalité OCR est utilisée

Pour développer avec Visual Studio, la solution `Agent AI Medical.sln` peut être ouverte directement.

## Installation

1. Cloner le dépôt :

   ```bash
   git clone https://github.com/AYoubaadd/AI-Medical-Diagnostic.git
   cd AI-Medical-Diagnostic
   ```

2. Restaurer les dépendances :

   ```bash
   dotnet restore
   ```

3. Configurer la chaîne de connexion SQL Server.

   La chaîne doit être enregistrée sous la clé `ConnectionStrings:DefaultConnection`. Avec les secrets utilisateur .NET, aucune chaîne de connexion n'est ajoutée au dépôt :

   ```bash
   dotnet user-secrets init
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
     "Server=localhost;Database=AI_Medical_Diagnostic;User Id=sa;Password=<mot-de-passe>;TrustServerCertificate=True"
   ```

   Remplacer les valeurs par celles de votre serveur SQL. Le projet possède déjà un `UserSecretsId`, donc la commande `dotnet user-secrets init` peut être omise si elle indique que les secrets sont déjà initialisés.

4. Appliquer les migrations Entity Framework :

   ```bash
   dotnet tool install --global dotnet-ef
   dotnet ef database update
   ```

   La commande `dotnet tool install` n'est nécessaire que si `dotnet-ef` n'est pas déjà installé.

5. Lancer l'application :

   ```bash
   dotnet run
   ```

   Ouvrir ensuite l'URL affichée dans le terminal, généralement `https://localhost:<port>`.

## Configuration alternative

Vous pouvez aussi fournir la chaîne de connexion via une variable d'environnement :

```bash
export ConnectionStrings__DefaultConnection="Server=localhost;Database=AI_Medical_Diagnostic;User Id=sa;Password=<mot-de-passe>;TrustServerCertificate=True"
```

Sur Windows PowerShell :

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=localhost;Database=AI_Medical_Diagnostic;User Id=sa;Password=<mot-de-passe>;TrustServerCertificate=True"
```

## Utilisation

1. Ouvrir la page d'accueil.
2. Créer un compte ou se connecter.
3. Choisir un diagnostic dédié ou lancer le diagnostic général.
4. Renseigner les champs demandés, puis envoyer le formulaire.
5. Consulter la classe prédite, sa confiance et les probabilités détaillées.

Pour le formulaire de dépression, un PDF ou une image peut être importé afin d'extraire automatiquement les informations reconnues. Le résultat de l'extraction doit toujours être vérifié avant la prédiction.

## Structure du projet

```text
.
├── Areas/Identity/          # Pages ASP.NET Core Identity
├── Controllers/             # Routes MVC et inférence ONNX
├── Data/                    # DbContext et migrations
├── Models/                  # Modèles de saisie et objets applicatifs
├── Views/                   # Vues Razor
├── tessdata/                # Données linguistiques Tesseract
└── wwwroot/
    ├── models/              # Modèles ONNX
    └── uploads/             # Répertoire de téléversement
```

## Modèles ONNX

Les modèles utilisés par l'application sont stockés dans `wwwroot/models` :

| Fichier | Usage |
| --- | --- |
| `cardiaque.onnx` | Maladie cardiaque |
| `thyroid.onnx` | Maladie thyroïdienne |
| `Depression.onnx` | Dépression |
| `Diabete.onnx` | Diabète |
| `CancerPoumon.onnx` | Cancer du poumon |
| `Alzheimer.onnx` | Classification d'image Alzheimer |
| `Tuberculose.onnx` | Classification d'image pulmonaire |
| `Hepatite.onnx` | Hépatite C |
| `Hypertension.onnx` | Hypertension |

Les modèles sont chargés à la demande par `DiagnosticController`. Toute modification de la structure d'un modèle peut nécessiter une adaptation des vecteurs d'entrée et des noms de sorties dans le contrôleur.

## Sécurité et données

- Les pages de diagnostic sont protégées par l'autorisation ASP.NET Core.
- Les secrets locaux doivent être stockés avec `dotnet user-secrets` ou une variable d'environnement.
- Ne jamais versionner une chaîne de connexion contenant un mot de passe.
- Les fichiers importés doivent être considérés comme sensibles et ne doivent pas être conservés plus longtemps que nécessaire.

## Limitations connues

- La qualité des prédictions dépend des modèles ONNX fournis et des données saisies.
- L'OCR peut produire des valeurs incorrectes ou incomplètes, notamment pour des documents mal numérisés.
- Les modèles sont des démonstrations techniques : ils ne sont pas validés comme dispositifs médicaux.
- La disponibilité de SQL Server et des bibliothèques natives Tesseract est nécessaire pour les fonctions correspondantes.

## Contribution

Les contributions sont les bienvenues :

1. Créer une branche dédiée.
2. Faire une modification ciblée et documentée.
3. Exécuter `dotnet build` avant de proposer la contribution.
4. Ouvrir une pull request en décrivant le problème, la solution et les tests effectués.

## Licence

Aucune licence n'est actuellement déclarée dans ce dépôt. Avant toute réutilisation, redistribution ou déploiement commercial, contactez le propriétaire du projet afin de connaître les conditions d'utilisation.
