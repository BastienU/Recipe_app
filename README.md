# Qu'est-ce qu'on mange ?

Site qui propose des repas à partir de ce qu'il y a réellement dans le frigo, les placards et le congélateur d'un foyer.

## Fonctionnalités prévues

- Foyers partagés : un utilisateur peut appartenir à plusieurs foyers (chez soi, chez ses parents…), chacun avec son propre stock.
- Stock par lots, avec emplacement (frigo, placard, congélateur) et date de péremption.
- Base de recettes commune, alimentée par les utilisateurs.
- Suggestions de recettes selon le stock du foyer, filtrables par difficulté et par temps de préparation ou de cuisson, en priorisant les ingrédients qui périment bientôt.
- Estimation des calories par personne (table Ciqual de l'ANSES).
- Interface en français par défaut, disponible en anglais. Installable sur l'écran d'accueil (PWA).

## Structure

| Projet | Rôle |
|---|---|
| `src/RecipeApp.Domain` | Entités du domaine, sans dépendance externe |
| `src/RecipeApp.Shared` | Objets échangés entre l'API et le front |
| `src/RecipeApp.Api` | API ASP.NET Core, EF Core + PostgreSQL |
| `src/RecipeApp.Web` | Front Blazor WebAssembly (PWA) |

## Hébergement

- API : Render (offre gratuite, image Docker)
- Front : Render, site statique
- Base de données : Neon (PostgreSQL, offre gratuite)
