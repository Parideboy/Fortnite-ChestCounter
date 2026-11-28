**English** · Download **`ChestCounter.exe`** below and run it. Nothing to install. Your history and settings are kept. This is a **pre-release of a community fork** of [Chest Counter](https://github.com/LED-N/Fortnite-ChestCounter): it gathers the improvements proposed to the original project, and it gets its updates from this fork. The weekly treasure hunt data still comes from the original project.

> **Turn on replays in Fortnite first**: *Settings → Game → Replays → Record Replays: On*. The tool only reads these replay files: no game modification, no access to the game's memory.

**What's new in 1.6.0**
- **Japanese**: the counter is now available in 日本語 (Settings, or `ChestCounter.exe --lang ja`). Many Japanese texts are machine-translated: corrections are welcome (thanks cherjp, upstream #1)
- **Replay cleanup (optional, off by default)**: deletes old replays that are already counted, keeping the newest ones and those of the last 7 days. Settings also has a manual review (file by file, with confirmation) and a list of protected files and folders. Deleted replays are gone for good: no Recycle Bin (thanks PabloLpzz, upstream #2)
- **Statistics in the report** (Report tab, after the chart): personal records, figures by mode, looting pace, chests and placement, treasure dry streak, when you play best (day × hour), opened or destroyed, vehicles, other containers and your squad. They follow the match filter
- **Match filter in the report**: show only the last match, the last 3, 5, 10, 20 or 50 matches, or all of them. Tiles, chart and tables follow, and the choice is remembered
- **More accurate treasures**: a treasure is credited to the chest of your own team that gave it, even if another player opened a chest at the same moment. Treasure names are no longer guessed from the item you hold afterwards, and buried chests get the right source. Replays still on your PC are analyzed again once (thanks cevival and koiseka, upstream #12 and #42)
- **Fixes**: the live estimate of a match no longer stays in the total when its replay is skipped or unreadable (upstream #12). A replay whose decryption key is missing or not yet written is now explained and tried again later, instead of failing with "Padding is invalid" (upstream #1)
- **Checksum**: each release comes with `ChestCounter.exe.sha256`, to check that your download is intact (thanks tbpg58, upstream #31)

Windows may show *"Windows protected your PC"* (unsigned exe): *More info → Run anyway*.

---

**Français** · Télécharge **`ChestCounter.exe`** ci-dessous et lance-le. Rien à installer. Ton historique et tes réglages sont conservés. Ceci est une **préversion d'un fork communautaire** de [Chest Counter](https://github.com/LED-N/Fortnite-ChestCounter) : elle rassemble les améliorations proposées au projet d'origine, et se met à jour depuis ce fork. Les données hebdomadaires de la chasse au trésor viennent toujours du projet d'origine.

> **Active d'abord les rediffusions dans Fortnite** : *Paramètres → Jeu → Rediffusions → Enregistrer les rediffusions : Activé*. L'outil lit uniquement ces fichiers replay : aucune modification du jeu, aucun accès à la mémoire du jeu.

**Nouveautés de la 1.6.0**
- **Japonais** : le compteur est maintenant disponible en 日本語 (Réglages, ou `ChestCounter.exe --lang ja`). Beaucoup de textes japonais sont traduits automatiquement : les corrections sont bienvenues (merci cherjp, #1 du projet d'origine)
- **Nettoyage des replays (facultatif, désactivé par défaut)** : supprime les anciens replays déjà comptés, en gardant les plus récents et ceux des 7 derniers jours. Les réglages proposent aussi une revue manuelle (fichier par fichier, avec confirmation) et une liste de fichiers et dossiers protégés. Les replays supprimés le sont définitivement : pas de corbeille (merci PabloLpzz, #2 du projet d'origine)
- **Statistiques dans le rapport** (onglet Rapport, après le graphique) : records personnels, chiffres par mode, rythme de fouille, coffres et classement, série sans trésor, quand tu joues le mieux (jour × heure), coffres ouverts ou détruits, véhicules, autres conteneurs et ton escouade. Elles suivent le filtre des parties
- **Filtre des parties dans le rapport** : n'affiche que la dernière partie, les 3, 5, 10, 20 ou 50 dernières, ou toutes. Les tuiles, le graphique et les tableaux suivent, et le choix est mémorisé
- **Trésors plus justes** : un trésor est attribué au coffre de ton équipe qui l'a donné, même si un autre joueur a ouvert un coffre au même moment. Le nom d'un trésor n'est plus deviné d'après l'objet tenu ensuite, et les coffres enterrés ont la bonne source. Les replays encore sur ton PC sont réanalysés une fois (merci cevival et koiseka, #12 et #42 du projet d'origine)
- **Corrections** : l'estimation en direct d'une partie ne reste plus dans le total quand son replay est ignoré ou illisible (#12 du projet d'origine). Un replay dont la clé de déchiffrement manque ou n'est pas encore écrite est maintenant expliqué et réessayé plus tard, au lieu d'échouer avec « Padding is invalid » (#1 du projet d'origine)
- **Somme de contrôle** : chaque version est accompagnée de `ChestCounter.exe.sha256`, pour vérifier que ton téléchargement est intact (merci tbpg58, #31 du projet d'origine)

Windows peut afficher « Windows a protégé votre ordinateur » (exe non signé) : *Informations complémentaires → Exécuter quand même*.

---

**Español** · Descarga **`ChestCounter.exe`** aquí abajo y ejecútalo. No hay nada que instalar. Tu historial y tus ajustes se conservan. Esta es una **versión preliminar de un fork comunitario** de [Chest Counter](https://github.com/LED-N/Fortnite-ChestCounter): reúne las mejoras propuestas al proyecto original y se actualiza desde este fork. Los datos semanales de la búsqueda del tesoro siguen viniendo del proyecto original.

> **Activa primero las repeticiones en Fortnite**: *Configuración → Juego → Repeticiones → Grabar repeticiones: Activado*. La herramienta solo lee estos archivos de repetición: ninguna modificación del juego, ningún acceso a la memoria del juego.

**Novedades de la 1.6.0**
- **Japonés**: el contador ya está disponible en 日本語 (Ajustes, o `ChestCounter.exe --lang ja`). Muchos textos en japonés están traducidos automáticamente: las correcciones son bienvenidas (gracias cherjp, #1 del proyecto original)
- **Limpieza de repeticiones (opcional, desactivada por defecto)**: elimina las repeticiones antiguas ya contadas y conserva las más recientes y las de los últimos 7 días. Los ajustes también ofrecen una revisión manual (archivo por archivo, con confirmación) y una lista de archivos y carpetas protegidos. Las repeticiones eliminadas no se pueden recuperar: no pasan por la Papelera (gracias PabloLpzz, #2 del proyecto original)
- **Estadísticas en el informe** (pestaña Informe, después del gráfico): récords personales, cifras por modo, ritmo de saqueo, cofres y puesto, racha sin tesoro, cuándo juegas mejor (día × hora), cofres abiertos o destruidos, vehículos, otros contenedores y tu escuadrón. Siguen el filtro de partidas
- **Filtro de partidas en el informe**: muestra solo la última partida, las 3, 5, 10, 20 o 50 últimas, o todas. Las fichas, el gráfico y las tablas se adaptan, y la elección se recuerda
- **Tesoros más precisos**: un tesoro se atribuye al cofre de tu equipo que lo dio, aunque otro jugador abriera un cofre en el mismo momento. El nombre de un tesoro ya no se adivina por el objeto que llevas después, y los cofres enterrados tienen el origen correcto. Las repeticiones que siguen en tu PC se vuelven a analizar una vez (gracias cevival y koiseka, #12 y #42 del proyecto original)
- **Correcciones**: la estimación en directo de una partida ya no se queda en el total cuando su repetición se omite o no se puede leer (#12 del proyecto original). Una repetición cuya clave de descifrado falta o aún no se ha escrito ahora se explica y se reintenta más tarde, en lugar de fallar con «Padding is invalid» (#1 del proyecto original)
- **Suma de comprobación**: cada versión incluye `ChestCounter.exe.sha256`, para comprobar que la descarga está intacta (gracias tbpg58, #31 del proyecto original)

Windows puede mostrar «Windows protegió su PC» (exe sin firmar): *Más información → Ejecutar de todas formas*.

---

**日本語** · 下の **`ChestCounter.exe`** をダウンロードして実行してください。インストールは不要です。これまでの記録と設定はそのまま引き継がれます。これは [Chest Counter](https://github.com/LED-N/Fortnite-ChestCounter) の**コミュニティフォークのプレリリース版**です。元のプロジェクトに提案された改善をまとめたもので、更新はこのフォークから届きます。毎週のお宝探しのデータは、引き続き元のプロジェクトから取得します。

> **まず Fortnite でリプレイを有効にしてください**：*設定 → ゲーム → リプレイ → リプレイを記録：オン*。このツールはリプレイファイルを読むだけで、ゲームの改変やゲームのメモリへのアクセスは一切行いません。

**1.6.0 の新機能**
- **日本語対応**：カウンターが日本語で使えるようになりました（設定、または `ChestCounter.exe --lang ja`）。日本語の多くは機械翻訳です。修正の提案を歓迎します（cherjp さんに感謝、元プロジェクトの #1）
- **リプレイの自動削除（任意・既定ではオフ）**：集計済みの古いリプレイを削除します。最新のものと直近7日間のものは残ります。設定では、1ファイルずつ確認しながら削除する手動確認と、保護するファイル・フォルダーの一覧も使えます。削除したリプレイはごみ箱に入らず、元に戻せません（PabloLpzz さんに感謝、元プロジェクトの #2）
- **レポートに統計を追加**（レポートタブ、グラフの下）：自己ベスト、モード別の数字、宝箱を開けるペース、宝箱の数と順位、お宝が出ていない連続数、よく活躍する時間帯（曜日×時間）、開けた宝箱と破壊した宝箱、乗り物、その他のコンテナ、スクワッド。試合フィルターに連動します
- **レポートの試合フィルター**：直近の1試合、3・5・10・20・50試合、またはすべての試合だけを表示できます。集計、グラフ、表が連動し、選択は記憶されます
- **お宝の判定がより正確に**：同じ瞬間に別のプレイヤーが宝箱を開けても、お宝は実際にそれを出した自分のチームの宝箱に正しく結び付けられます。その後に持っていたアイテムからお宝の名前を推測しなくなり、埋められた宝箱の入手元も正しくなりました。PC に残っているリプレイは一度だけ再解析されます（cevival さん、koiseka さんに感謝、元プロジェクトの #12 と #42）
- **修正**：リプレイがスキップされた場合や読めなかった場合に、その試合のライブ推定値が合計に残らなくなりました（元プロジェクトの #12）。復号キーがない、またはまだ書き込まれていないリプレイは、「Padding is invalid」で失敗する代わりに理由を表示し、あとで再試行します（元プロジェクトの #1）
- **チェックサム**：各リリースに `ChestCounter.exe.sha256` が付属し、ダウンロードしたファイルが破損していないか確認できます（tbpg58 さんに感謝、元プロジェクトの #31）

Windows に「Windows によって PC が保護されました」と表示される場合があります（署名なしの exe のため）：*詳細情報 → 実行* を選んでください。
