# Banana Menu

Menu BepInEx 5 pour Gorilla Tag Steam. **F8** ou **H** ouvre ou masque le panneau; **Close** le ferme. Avec WalkSimulator, **Échap** reste disponible pour déverrouiller la souris et cliquer les contrôles.

L’onglet Session affiche en direct l’état de connexion, la salle, le mode et le nombre de joueurs. L’onglet Moderation est actif uniquement en salle privée avec le rôle master. En mode Infection, il propose Tag All avec confirmation et un Tag Gun PC (viseur central + clic gauche, panneau masqué). La liste des joueurs propose Kick avec confirmation. L’onglet Display propose l’horloge locale, un espacement compact, la remise à zéro de la position du panneau et la sauvegarde des réglages. L’onglet Performance mesure le FPS et le temps de frame, et propose un profil PC réversible qui réduit le coût des ombres, de l’anti-aliasing et du LOD.

Le menu limite aussi certaines mises à jour : l’horloge se rafraîchit une fois par seconde, la liste des joueurs est relue deux fois par seconde et le Tag Gun ne fait sa vérification de cible qu’au clic.

## Construire

Le projet attend le SDK .NET et référence les assemblies déjà présents dans le dossier du jeu. Depuis PowerShell, dans ce dossier :

```powershell
dotnet build -c Release
```

Si le jeu est ailleurs :

```powershell
dotnet build -c Release -p:GameDir="D:\SteamLibrary\steamapps\common\Gorilla Tag"
```

Après compilation, `bin/Release/netstandard2.1/BananaMenu.dll` peut être copié dans `Gorilla Tag/BepInEx/plugins`. Le projet ne modifie pas les fichiers du jeu. Les commandes de tag et de kick n’apparaissent que pour le master d’une salle privée.

## Compilation GitHub Actions

Le workflow `.github/workflows/build.yml` utilise un runner Windows auto-hébergé, car il doit lire les assemblies Gorilla Tag déjà présentes sur ton PC. Configure le runner GitHub Actions sur ce PC, puis un push sur `main`/`master` ou un lancement manuel compile le plugin et publie le DLL comme artefact du run. Les DLL du jeu ne sont pas ajoutées au dépôt.
