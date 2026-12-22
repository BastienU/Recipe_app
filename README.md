# Qu'est-ce qu'on mange ?

Site qui propose des repas à partir de ce qu'il y a réellement dans le frigo, les placards et le congélateur d'un foyer.

## Fonctionnalités

- Foyers partagés : un utilisateur peut appartenir à plusieurs foyers (chez soi, chez ses parents…), chacun avec son propre stock, ses ustensiles et sa liste de courses. On rejoint un foyer avec son code d'invitation.
- Stock par lots, avec emplacement (frigo, placard, congélateur), date de péremption, paquets (« 3 × 125 g ») et précision (« chocolat »). Saisie rapide de plusieurs produits d'un coup, écrite ou dictée.
- Référentiel d'ingrédients commun, avec recherche tolérante aux fautes et sortes d'ingrédients (des spaghetti comptent comme des pâtes).
- Base de recettes commune : recettes fournies avec le site (dont une partie adaptée de TheMealDB) et recettes écrites par les utilisateurs, avec leur source.
- Suggestions de recettes selon le stock et les ustensiles du foyer, filtrables par type de plat, temps et difficulté, en priorisant les produits qui périment bientôt.
- « J'ai cuisiné ce plat » retire les quantités utilisées du stock ; les ingrédients manquants s'ajoutent à la liste de courses.
- Liste de courses : cocher un produit acheté l'ajoute au stock, et les produits utilisés récemment qui manquent sont proposés.
- Interface en français, installable sur l'écran d'accueil du téléphone (PWA).

## Pistes

- Estimation des calories par personne (table Ciqual de l'ANSES).
- Interface en anglais.

## Structure

| Projet | Rôle |
|---|---|
| `src/RecipeApp.Domain` | Entités du domaine, sans dépendance externe |
| `src/RecipeApp.Shared` | Objets échangés entre l'API et le front |
| `src/RecipeApp.Api` | API ASP.NET Core, EF Core + PostgreSQL |
| `src/RecipeApp.Web` | Front Blazor WebAssembly (PWA) |

## Hébergement

- API : Azure Container Apps (quota gratuit, abonnement Azure for Students, une seule instance). Elle se met en veille après 5 minutes sans requête et se réveille en 6 à 7 secondes. `publish-api.yml` construit l'image, la stocke sur le registre de GitHub et la déploie à chaque push sur `main`, avec l'identité Azure décrite dans `infra/github-deploy.json`.
- API de secours : Render (offre gratuite), sur la même base de données. Pour y revenir, mettre son adresse dans la variable GitHub Actions `API_BASE_URL`, puis relancer `deploy-web.yml`.
- Front : GitHub Pages (workflow `deploy-web.yml`)
- Base de données : Neon (PostgreSQL, offre gratuite)
