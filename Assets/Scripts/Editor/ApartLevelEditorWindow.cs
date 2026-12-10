using System.Collections.Generic;
using Scripts.Core;
using Scripts.Data;
using Scripts.Data.Actor;
using Scripts.Data.Conflict;
using Scripts.Data.Level;
using Scripts.Data.Location;
using Scripts.View;
using UnityEditor;
using UnityEngine;

namespace Scripts.Editor
{
    public sealed class ApartLevelEditorWindow : EditorWindow
    {
        [SerializeField] private LevelsDB database;
        [SerializeField] private LevelData draft;
        [SerializeField] private int levelNumber = 1;
        [SerializeField] private bool dirty;
        private enum RowAction { None, Up, Down, Remove }
        private Vector2 scroll;
        private static readonly string[] TabNames = { "Уровень", "Локации", "Персонажи", "Конфликты", "Проверка" };
        [SerializeField] private int selectedTab;
        private CrossingSolverResult validationResult;
        private ActorGraphics graphics;

        [MenuItem("Apart/Levels/Level Editor")]
        public static void Open()
        {
            GetWindow<ApartLevelEditorWindow>("Уровни Apart").Show();
        }

        public static void Open(LevelsDB selected)
        {
            var window = GetWindow<ApartLevelEditorWindow>("Уровни Apart");
            window.Save();
            window.database = selected;
            window.LoadLevel(1);
            window.Show();
        }

        private void OnEnable()
        {
            minSize = new Vector2(620, 640);
            Undo.undoRedoPerformed += ReloadAfterUndo;
            if (database == null)
                database = AssetDatabase.LoadAssetAtPath<LevelsDB>("Assets/Resources/" + LinkKeeper.levelsDatabase + ".asset");
            if (draft == null || !dirty)
                LoadLevel(levelNumber);
            graphics = Resources.Load<ActorGraphics>(LinkKeeper.actorGraphics);
        }

        private void OnDisable()
        {
            Save();
            Undo.undoRedoPerformed -= ReloadAfterUndo;
        }

        private void ReloadAfterUndo()
        {
            LoadLevel(levelNumber);
            Repaint();
        }

        private void OnGUI()
        {
            var selected = (LevelsDB)EditorGUILayout.ObjectField("База уровней", database, typeof(LevelsDB), false);
            if (selected != database)
            {
                Save();
                database = selected;
                LoadLevel(1);
            }
            if (database == null)
            {
                if (GUILayout.Button("Создать базу уровней"))
                    CreateDatabase();
                return;
            }

            DrawToolbar();
            if (draft == null)
                return;

            selectedTab = GUILayout.Toolbar(selectedTab, TabNames);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (selectedTab == 4)
            {
                DrawValidation();
            }
            else
            {
                // Compare actual data so navigation and repaint never invalidate the result.
                string before = JsonUtility.ToJson(draft);
                switch (selectedTab)
                {
                    case 0: DrawSettings(); break;
                    case 1: DrawLocations(); break;
                    case 2: DrawActors(); break;
                    case 3: DrawConflicts(); break;
                }
                if (before != JsonUtility.ToJson(draft))
                {
                    dirty = true;
                    validationResult = null;
                }
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("←", GUILayout.Width(30)))
                SwitchLevel(levelNumber - 1);
            GUILayout.Label($"{levelNumber} / {database.GetLastLevelNumber()}");
            if (GUILayout.Button("→", GUILayout.Width(30)))
                SwitchLevel(levelNumber + 1);
            if (GUILayout.Button("Добавить"))
            {
                Save();
                Undo.RecordObject(database, "Add level");
                database.AddLevel();
                PersistDatabase();
                LoadLevel(database.GetLastLevelNumber());
            }
            using (new EditorGUI.DisabledScope(draft == null))
            {
                if (GUILayout.Button("Копировать"))
                {
                    Save();
                    Undo.RecordObject(database, "Duplicate level");
                    database.AddLevelFromTemplate(draft);
                    PersistDatabase();
                    LoadLevel(database.GetLastLevelNumber());
                }
                if (GUILayout.Button("Удалить"))
                {
                    Undo.RecordObject(database, "Remove level");
                    database.RemoveLevel(levelNumber);
                    PersistDatabase();
                    LoadLevel(levelNumber);
                }
                if (GUILayout.Button(dirty ? "Сохранить *" : "Сохранить"))
                    Save();
            }
            EditorGUILayout.EndHorizontal();
        }

        private void DrawSettings()
        {
            EditorGUILayout.LabelField("Уровень", EditorStyles.boldLabel);
            draft.LevelName = EditorGUILayout.TextField("Название", draft.LevelName);
            draft.BoatCapacity = EditorGUILayout.IntField("Места в лодке", draft.BoatCapacity);
            draft.BoatMoveDuration = EditorGUILayout.FloatField("Переправа, секунд", draft.BoatMoveDuration);
            draft.AllowEmptyBoat = EditorGUILayout.Toggle("Пустая лодка разрешена", draft.AllowEmptyBoat);
            draft.ThreeStarCrossings = EditorGUILayout.IntField("3 звезды: максимум ходов", draft.ThreeStarCrossings);
            draft.TwoStarCrossings = EditorGUILayout.IntField("2 звезды: максимум ходов", draft.TwoStarCrossings);
        }

        private void DrawLocations()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Локации — по порядку маршрута", EditorStyles.boldLabel);
            for (int i = 0; i < draft.Locations.Count; i++)
            {
                var location = draft.Locations[i];
                EditorGUILayout.BeginVertical("box");
                RowAction action = DrawRowActions(i, draft.Locations.Count);
                if (location != null)
                {
                    EditorGUILayout.LabelField("ID", location.Id);
                    location.DisplayName = EditorGUILayout.TextField("Название", location.DisplayName);
                    location.Type = (LocationType)EditorGUILayout.EnumPopup("Тип", location.Type);
                }
                else
                    EditorGUILayout.HelpBox("Пустая локация: удалите её и добавьте новую.", MessageType.Warning);
                EditorGUILayout.EndVertical();
                if (action == RowAction.None)
                    continue;
                ApplyRowAction(draft.Locations, i, action);
                dirty = true;
                break;
            }
            if (GUILayout.Button("Добавить остров"))
            {
                draft.Locations.Add(new LocationData { Id = System.Guid.NewGuid().ToString("N"), DisplayName = "Остров" });
                dirty = true;
            }
        }

        private void DrawActors()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Персонажи", EditorStyles.boldLabel);
            for (int i = 0; i < draft.Actors.Count; i++)
            {
                var actor = draft.Actors[i];
                EditorGUILayout.BeginVertical("box");
                RowAction action = DrawRowActions(i, draft.Actors.Count);
                if (actor != null)
                {
                    DrawActorIdentity(actor);
                    actor.DisplayName = EditorGUILayout.TextField("Название", actor.DisplayName);
                    actor.StartLocationId = DrawLocationChoice("Старт", actor.StartLocationId);
                    actor.TargetLocationId = DrawLocationChoice("Цель", actor.TargetLocationId);
                }
                else
                    EditorGUILayout.HelpBox("Пустой персонаж: удалите его и добавьте нового.", MessageType.Warning);
                EditorGUILayout.EndVertical();
                if (action == RowAction.None)
                    continue;
                var oldIndices = new List<int>();
                for (int index = 0; index < draft.Actors.Count; index++)
                    oldIndices.Add(index);
                ApplyRowAction(oldIndices, i, action);
                ApplyRowAction(draft.Actors, i, action);
                draft.Conflicts = draft.Conflicts.Remap(oldIndices);
                dirty = true;
                break;
            }
            if (GUILayout.Button("Добавить персонажа"))
            {
                draft.Actors.Add(new ActorData
                {
                    Id = "", DisplayName = "Персонаж",
                    StartLocationId = draft.GetLocation(draft.BoatStartLocationIndex)?.Id ?? "",
                    TargetLocationId = draft.GetLocation(draft.FinishLocationIndex)?.Id ?? ""
                });
                draft.Conflicts.EnsureSize(draft.Actors.Count);
                dirty = true;
            }
        }

        private void DrawActorIdentity(ActorData actor)
        {
            var ids = new List<string> { actor.Id ?? "" };
            if (graphics != null && graphics.elements != null)
                foreach (var element in graphics.elements)
                    if (element != null && !string.IsNullOrEmpty(element.Id) && !ids.Contains(element.Id))
                        ids.Add(element.Id);
            if (ids.Count == 1)
                actor.Id = EditorGUILayout.TextField("ID из ActorGraphics", actor.Id);
            else
                actor.Id = ids[EditorGUILayout.Popup("Персонаж из каталога", 0, ids.ToArray())];

            ActorElement element = graphics == null ? null : graphics.Get(actor.Id);
            if (element?.Prefab == null)
            {
                EditorGUILayout.HelpBox("Для этого ID не назначен префаб в ActorGraphics.", MessageType.Warning);
                return;
            }

            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.ObjectField("Префаб", element.Prefab, typeof(GameObject), false);

            Rect swatch = EditorGUILayout.GetControlRect();
            EditorGUI.LabelField(new Rect(swatch.x, swatch.y, EditorGUIUtility.labelWidth, swatch.height), "Цвет префаба");
            EditorGUI.DrawRect(new Rect(swatch.x + EditorGUIUtility.labelWidth, swatch.y + 2f, 64f, swatch.height - 4f), graphics.GetColor(actor.Id));
        }

        private string DrawLocationChoice(string label, string id)
        {
            var ids = new List<string> { id ?? "" };
            var labels = new List<string> { draft.GetLocation(draft.GetLocationIndex(id))?.DisplayName ?? "Не задана / удалена" };
            foreach (var location in draft.Locations)
            {
                if (location == null || ids.Contains(location.Id))
                    continue;
                ids.Add(location.Id);
                labels.Add(location.DisplayName);
            }
            return ids[EditorGUILayout.Popup(label, 0, labels.ToArray())];
        }

        private void DrawConflicts()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Кого нельзя оставлять вместе", EditorStyles.boldLabel);
            if (draft.Conflicts.Size != draft.Actors.Count || !draft.Conflicts.IsValid)
            {
                EditorGUILayout.HelpBox("Матрица не соответствует списку персонажей.", MessageType.Warning);
                if (GUILayout.Button("Пересоздать матрицу конфликтов"))
                {
                    draft.Conflicts = new ConflictMatrix();
                    draft.Conflicts.EnsureSize(draft.Actors.Count);
                    dirty = true;
                }
                return;
            }
            var names = new List<string>();
            var colors = new List<Color>();
            foreach (var actor in draft.Actors)
            {
                names.Add(actor?.DisplayName ?? "Пустой персонаж");
                colors.Add(graphics == null ? Color.white : graphics.GetColor(actor?.Id));
            }
            Rect rect = GUILayoutUtility.GetRect(position.width - 30, ConflictGridGUI.GetHeight(names.Count));
            ConflictGridGUI.Draw(rect, names, names.Count, draft.Conflicts.IsIncompatible,
                (a, b, value) => { draft.Conflicts.SetIncompatible(a, b, value); dirty = true; validationResult = null; }, colors);
        }

        private void DrawValidation()
        {
            EditorGUILayout.LabelField("Проверка проходимости", EditorStyles.boldLabel);
            var errors = draft.ValidateDefinition();
            if (errors.Count > 0)
                EditorGUILayout.HelpBox(string.Join("\n", errors), MessageType.Warning);

            using (new EditorGUI.DisabledScope(errors.Count > 0))
            {
                if (GUILayout.Button("Проверить уровень", GUILayout.Height(30)))
                    validationResult = CrossingSolver.Solve(draft);
            }

            if (validationResult == null)
            {
                EditorGUILayout.HelpBox("Проверьте уровень, чтобы узнать минимум переправ и получить рекомендации для звёзд.", MessageType.Info);
                return;
            }
            if (!validationResult.IsSolvable)
            {
                EditorGUILayout.HelpBox(validationResult.Message, MessageType.Warning);
                return;
            }

            int optimum = validationResult.MinimumCrossings;
            EditorGUILayout.HelpBox("Уровень проходим. Минимальное число переправ: " + optimum + ".", MessageType.Info);
            if (optimum == 0)
            {
                EditorGUILayout.HelpBox("Уровень завершён уже в стартовом состоянии. Измените стартовые позиции перед настройкой звёзд.", MessageType.Warning);
                return;
            }

            int twoStarLimit = optimum + 2;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Предлагаемые лимиты", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("3 звезды", "Не больше " + optimum + " переправ");
            EditorGUILayout.LabelField("2 звезды", "Не больше " + twoStarLimit + " переправ");
            EditorGUILayout.LabelField("1 звезда", "Любое более длинное корректное решение");
            EditorGUILayout.HelpBox("Для трёх звёзд нужен оптимальный путь. Для двух допускается одна дополнительная поездка туда и обратно (+2 переправы).", MessageType.Info);
            EditorGUILayout.LabelField("Текущие лимиты", $"3★: {draft.ThreeStarCrossings}; 2★: {draft.TwoStarCrossings}");
            if (GUILayout.Button("Применить предложенные лимиты"))
            {
                draft.ThreeStarCrossings = optimum;
                draft.TwoStarCrossings = twoStarLimit;
                dirty = true;
            }
        }

        private static RowAction DrawRowActions(int index, int count)
        {
            RowAction action = RowAction.None;
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label((index + 1).ToString());
            using (new EditorGUI.DisabledScope(index == 0))
                if (GUILayout.Button("↑", GUILayout.Width(28))) action = RowAction.Up;
            using (new EditorGUI.DisabledScope(index + 1 == count))
                if (GUILayout.Button("↓", GUILayout.Width(28))) action = RowAction.Down;
            if (GUILayout.Button("Удалить", GUILayout.Width(70))) action = RowAction.Remove;
            EditorGUILayout.EndHorizontal();
            return action;
        }

        private static void ApplyRowAction<T>(List<T> items, int index, RowAction action)
        {
            if (action == RowAction.Remove)
                items.RemoveAt(index);
            else
            {
                int target = index + (action == RowAction.Up ? -1 : 1);
                T item = items[index];
                items[index] = items[target];
                items[target] = item;
            }
        }

        private void SwitchLevel(int number)
        {
            Save();
            LoadLevel(number);
        }

        private void LoadLevel(int number)
        {
            levelNumber = Mathf.Clamp(number, 1, Mathf.Max(1, database == null ? 0 : database.GetLastLevelNumber()));
            draft = database == null ? null : database.GetLevel(levelNumber);
            dirty = false;
            validationResult = null;
            if (draft == null)
                return;
            draft.Locations = draft.Locations ?? new List<LocationData>();
            draft.Actors = draft.Actors ?? new List<ActorData>();
            draft.Conflicts = draft.Conflicts ?? new ConflictMatrix();
        }

        private void Save()
        {
            if (!dirty || database == null || draft == null)
                return;
            Undo.RecordObject(database, "Edit level");
            database.EditLevel(levelNumber, draft);
            PersistDatabase();
            dirty = false;
        }

        private void PersistDatabase()
        {
            EditorUtility.SetDirty(database);
            AssetDatabase.SaveAssets();
        }

        private void CreateDatabase()
        {
            string path = EditorUtility.SaveFilePanelInProject("Создать базу", "LevelsDataBase", "asset", "Выберите папку");
            if (string.IsNullOrEmpty(path))
                return;
            database = CreateInstance<LevelsDB>();
            database.AddLevel();
            AssetDatabase.CreateAsset(database, path);
            PersistDatabase();
            LoadLevel(1);
        }
    }
}
