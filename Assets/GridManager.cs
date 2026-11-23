using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;

public class GridManager : MonoBehaviour
{
    [Header("Настройки сетки")]
    public int width = 8;
    public int height = 8;
    public float cellSize = 1.5f;

    // Текущий выбранный инструмент
    private ComponentType selectedType = ComponentType.Battery;

    // Словарь для хранения занятых клеток и объектов на них
    private Dictionary<Vector2Int, CircuitComponent> placedComponents = new Dictionary<Vector2Int, CircuitComponent>();

    // Список только созданных деталей (чтобы кнопка "Сброс" их удаляла, а сетку не трогала)
    private List<GameObject> spawnedParts = new List<GameObject>();

    // UI элементы
    private Text toastText;
    private float toastTimer = 0f;

    void Start()
    {
        // Очищаем сцену от случайно оставленных объектов при перезапуске
        foreach (var obj in FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            if (obj.name == "Main Camera" || obj.name == "Directional Light" || obj.name == "GameManager") continue;
            Destroy(obj);
        }

        // Настройка камеры (чтобы сетка влезала идеально)
        Camera.main.transform.position = new Vector3(5.25f, 15f, 0f);
        Camera.main.transform.rotation = Quaternion.Euler(70f, 0f, 0f);

        GenerateGrid();
        CreateUI();
    }

    void Update()
    {
        // Таймер для исчезновения всплывающих сообщений
        if (toastTimer > 0)
        {
            toastTimer -= Time.deltaTime;
            if (toastTimer <= 0) toastText.text = "";
        }
    }

    // --- ГЕНЕРАЦИЯ СЕТКИ ---
    void GenerateGrid()
    {
        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < height; z++)
            {
                GameObject cell = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cell.transform.position = new Vector3(x * cellSize, 0, z * cellSize);
                cell.transform.localScale = new Vector3(cellSize * 0.95f, 0.1f, cellSize * 0.95f);

                // Красивый темно-синий цвет клетки
                cell.GetComponent<Renderer>().material.color = new Color(0.1f, 0.12f, 0.18f);
                cell.name = "Cell_" + x + "_" + z;

                // Вешаем скрипт клика
                cell.AddComponent<GridCell>().Init(new Vector2Int(x, z), this);
            }
        }
    }

    // --- РАЗМЕЩЕНИЕ ДЕТАЛЕЙ ---
    public void SetSelectedType(int typeIndex)
    {
        selectedType = (ComponentType)typeIndex;
        ShowToast("Выбран: " + selectedType.ToString());
    }

    public void PlaceComponent(Vector2Int pos)
    {
        // Если клетка занята - выходим
        if (placedComponents.ContainsKey(pos))
        {
            ShowToast("Ошибка: Клетка уже занята!");
            return;
        }

        GameObject newObj = null;
        Vector3 spawnPos = new Vector3(pos.x * cellSize, 0.5f, pos.y * cellSize);

        // Создаем 3D модель в зависимости от выбора
        switch (selectedType)
        {
            case ComponentType.Battery:
                newObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                newObj.GetComponent<Renderer>().material.color = new Color(0.8f, 0.2f, 0.2f);
                newObj.transform.localScale = new Vector3(0.8f, 1f, 0.8f);
                break;
            case ComponentType.Resistor:
                newObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                newObj.GetComponent<Renderer>().material.color = new Color(0.2f, 0.4f, 0.8f);
                newObj.transform.localScale = new Vector3(0.4f, 0.4f, 0.4f);
                newObj.transform.rotation = Quaternion.Euler(0, 0, 90);
                break;
            case ComponentType.Lamp:
                newObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                newObj.GetComponent<Renderer>().material.color = Color.gray;
                newObj.transform.localScale = new Vector3(0.6f, 0.6f, 0.6f);
                break;
            case ComponentType.Wire:
                newObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                newObj.GetComponent<Renderer>().material.color = new Color(0.8f, 0.8f, 0.2f);
                newObj.transform.localScale = new Vector3(0.1f, 0.6f, 0.1f);
                newObj.transform.rotation = Quaternion.Euler(0, 0, 90);
                break;
        }

        newObj.name = selectedType.ToString() + "_" + pos.x + "_" + pos.y;
        newObj.transform.position = spawnPos;

        // Добавляем компонент данных
        CircuitComponent comp = newObj.AddComponent<CircuitComponent>();
        comp.type = selectedType;
        comp.gridPosition = pos;

        // Задаем базовые значения
        if (selectedType == ComponentType.Battery) comp.value1 = 12f;
        if (selectedType == ComponentType.Resistor) comp.value1 = 2f;

        placedComponents.Add(pos, comp);
        spawnedParts.Add(newObj);
    }

    // --- ПРОВЕРКА ЦЕПИ ---
    public void CheckCircuit()
    {
        CircuitComponent battery = null;
        CircuitComponent resistor = null;
        List<CircuitComponent> lamps = new List<CircuitComponent>();

        // Ищем детали на поле
        foreach (var comp in placedComponents.Values)
        {
            if (comp.type == ComponentType.Battery) battery = comp;
            if (comp.type == ComponentType.Resistor) resistor = comp;
            if (comp.type == ComponentType.Lamp) lamps.Add(comp);
        }

        // Проверка на наличие всех элементов
        if (battery == null || resistor == null || lamps.Count == 0)
        {
            ShowToast("Ошибка: Не хватает деталей! Нужны Батарейка, Резистор и Лампочка.");
            return;
        }

        // Расчет тока (Закон Ома I = U / R)
        float i = battery.value1 / resistor.value1;

        // Зажигаем лампочки
        foreach (var lamp in lamps)
        {
            lamp.GetComponent<Renderer>().material.color = Color.yellow;
            lamp.GetComponent<Renderer>().material.EnableKeyword("_EMISSION");
            lamp.GetComponent<Renderer>().material.SetColor("_EmissionColor", Color.yellow * 2f);
        }

        ShowToast("УСПЕХ! Цепь собрана. Сила тока = " + i.ToString("F2") + " А");
    }

    // --- ОЧИСТКА СХЕМЫ ---
    public void ClearCircuit()
    {
        foreach (var part in spawnedParts)
        {
            Destroy(part);
        }

        placedComponents.Clear();
        spawnedParts.Clear();
        ShowToast("Схема полностью очищена.");
    }

    // --- UI И УВЕДОМЛЕНИЯ ---
    void ShowToast(string message)
    {
        toastText.text = message;
        toastTimer = 3f; // Сообщение висит 3 секунды
    }

    void CreateUI()
    {
        // Создаем Canvas
        GameObject canvasGO = new GameObject("Canvas");
        Canvas canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        // Делаем четкий шрифт (подгоняем под 1920x1080)
        CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasGO.AddComponent<GraphicRaycaster>();

        // Проверяем EventSystem
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }

        // === ЛЕВАЯ ПАНЕЛЬ С ИНСТРУМЕНТАМИ ===
        GameObject leftPanel = new GameObject("LeftPanel");
        leftPanel.transform.SetParent(canvasGO.transform, false);
        RectTransform lprt = leftPanel.AddComponent<RectTransform>();
        lprt.anchorMin = new Vector2(0, 0.5f);
        lprt.anchorMax = new Vector2(0, 0.5f);
        lprt.pivot = new Vector2(0, 0.5f);
        lprt.anchoredPosition = new Vector2(20, 0);
        lprt.sizeDelta = new Vector2(250, 400);
        leftPanel.AddComponent<Image>().color = new Color(0.05f, 0.05f, 0.1f, 0.95f);

        // Заголовок
        GameObject titleGO = new GameObject("Title");
        titleGO.transform.SetParent(leftPanel.transform, false);
        Text title = titleGO.AddComponent<Text>();
        title.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        title.text = "КОМПОНЕНТЫ";
        title.fontSize = 22;
        title.color = Color.cyan;
        title.alignment = TextAnchor.MiddleCenter;
        RectTransform trt = titleGO.GetComponent<RectTransform>();
        trt.anchoredPosition = new Vector2(0, 150);
        trt.sizeDelta = new Vector2(250, 50);

        // Кнопки
        CreateButton(leftPanel.transform, "Батарейка (12V)", new Vector2(0, 80), () => SetSelectedType(0), new Color(0.5f, 0.1f, 0.1f));
        CreateButton(leftPanel.transform, "Резистор (2 Ом)", new Vector2(0, 10), () => SetSelectedType(1), new Color(0.1f, 0.1f, 0.5f));
        CreateButton(leftPanel.transform, "Лампочка", new Vector2(0, -60), () => SetSelectedType(2), new Color(0.5f, 0.5f, 0.1f));
        CreateButton(leftPanel.transform, "Провод", new Vector2(0, -130), () => SetSelectedType(3), new Color(0.3f, 0.3f, 0.3f));

        // === ПРАВАЯ НИЖНЯЯ ПАНЕЛЬ (КНОПКИ ДЕЙСТВИЙ) ===
        GameObject rightPanel = new GameObject("RightPanel");
        rightPanel.transform.SetParent(canvasGO.transform, false);
        RectTransform rprt = rightPanel.AddComponent<RectTransform>();
        rprt.anchorMin = new Vector2(1, 0);
        rprt.anchorMax = new Vector2(1, 0);
        rprt.pivot = new Vector2(1, 0);
        rprt.anchoredPosition = new Vector2(-20, 20);
        rprt.sizeDelta = new Vector2(250, 150);
        rightPanel.AddComponent<Image>().color = new Color(0.05f, 0.05f, 0.1f, 0.95f);

        CreateButton(rightPanel.transform, "ПРОВЕРИТЬ ЦЕПЬ", new Vector2(0, 35), CheckCircuit, new Color(0.1f, 0.6f, 0.1f));
        CreateButton(rightPanel.transform, "СБРОСИТЬ", new Vector2(0, -35), ClearCircuit, new Color(0.6f, 0.1f, 0.1f));

        // === НИЖНИЙ ТЕКСТ-УВЕДОМЛЕНИЕ ===
        GameObject toastGO = new GameObject("ToastText");
        toastGO.transform.SetParent(canvasGO.transform, false);
        toastText = toastGO.AddComponent<Text>();
        toastText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        toastText.fontSize = 28;
        toastText.color = Color.white;
        toastText.alignment = TextAnchor.MiddleCenter;
        RectTransform tostrt = toastGO.GetComponent<RectTransform>();
        tostrt.anchorMin = new Vector2(0.5f, 0);
        tostrt.anchorMax = new Vector2(0.5f, 0);
        tostrt.pivot = new Vector2(0.5f, 0);
        tostrt.anchoredPosition = new Vector2(0, 30);
        tostrt.sizeDelta = new Vector2(800, 60);
    }

    // Универсальная функция создания кнопки
    void CreateButton(Transform parent, string text, Vector2 pos, UnityEngine.Events.UnityAction action, Color color)
    {
        GameObject btnGO = new GameObject("Button");
        btnGO.transform.SetParent(parent, false);
        Image img = btnGO.AddComponent<Image>();
        img.color = color;
        Button btn = btnGO.AddComponent<Button>();
        btn.onClick.AddListener(action);
        RectTransform rt = btnGO.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(220, 50);

        GameObject textGO = new GameObject("Text");
        textGO.transform.SetParent(btnGO.transform, false);
        Text t = textGO.AddComponent<Text>();
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.text = text;
        t.fontSize = 18;
        t.color = Color.white;
        t.alignment = TextAnchor.MiddleCenter;
        RectTransform trt = textGO.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.sizeDelta = Vector2.zero;
    }
}

// ==========================================
// ВСПОМОГАТЕЛЬНЫЕ КЛАССЫ (ОСТАВЬ ИХ ВНИЗУ)
// ==========================================

// Скрипт для обработки клика по клетке сетки
public class GridCell : MonoBehaviour
{
    public Vector2Int gridPos;
    public GridManager manager;

    public void Init(Vector2Int pos, GridManager mgr)
    {
        gridPos = pos;
        manager = mgr;
    }

    void OnMouseDown()
    {
        manager.PlaceComponent(gridPos);
    }
}

// Перечисление типов деталей
public enum ComponentType { Battery, Resistor, Lamp, Wire }

// Скрипт данных, который вешается на каждую деталь
public class CircuitComponent : MonoBehaviour
{
    public ComponentType type;
    public float value1;
    public Vector2Int gridPosition;
}
