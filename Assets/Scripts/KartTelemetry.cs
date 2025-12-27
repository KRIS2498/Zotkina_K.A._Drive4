using UnityEngine;

public class KartTelemetry : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private KartController kartController;
    [SerializeField] private KartEngine kartEngine;
    [SerializeField] private KartAero kartAero;
    [SerializeField] private CarSuspension carSuspension;
    [SerializeField] private Rigidbody rb;

    [Header("UI Settings")]
    [SerializeField] private int fontSize = 12;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color warningColor = Color.yellow;
    [SerializeField] private Color dangerColor = Color.red;

    // Стили будут созданы в OnGUI
    private GUIStyle labelStyle;
    private GUIStyle valueStyle;
    private bool stylesInitialized = false;

    private float[] suspensionForces = new float[4]; // FL, FR, RL, RR
    private float[] wheelDistances = new float[4];
    private float[] compressionValues = new float[4];
    private float dragForce;
    private float downforce;

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
    }

    private void InitializeStyles()
    {
        if (stylesInitialized) return;

        labelStyle = new GUIStyle()
        {
            fontSize = fontSize,
            normal = { textColor = normalColor },
            alignment = TextAnchor.MiddleLeft
        };

        valueStyle = new GUIStyle()
        {
            fontSize = fontSize + 2,
            fontStyle = FontStyle.Bold,
            normal = { textColor = normalColor },
            alignment = TextAnchor.MiddleLeft
        };

        stylesInitialized = true;
    }

    private void Update()
    {
        UpdateTelemetryData();
    }

    private void UpdateTelemetryData()
    {
        // Обновляем данные каждый кадр
        if (kartAero != null)
        {
            // Нужно добавить публичные свойства в KartAero
        }

        if (carSuspension != null)
        {
            // Нужно добавить публичные свойства в CarSuspension
        }
    }

    private void OnGUI()
    {
        if (rb == null) return;

        // Инициализируем стили в OnGUI
        if (!stylesInitialized)
        {
            InitializeStyles();
        }

        // Настройки окна
        int windowWidth = 450;
        int windowHeight = 650;
        Rect windowRect = new Rect(10, 10, windowWidth, windowHeight);

        // Фон окна
        GUI.Box(windowRect, "ТЕЛЕМЕТРИЯ КАРТИНГА");

        // Начальные позиции
        int x = 20;
        int y = 30;
        int lineHeight = 25;
        int sectionSpacing = 10;

        // ? СКОРОСТЬ АВТОМОБИЛЯ
        GUI.Label(new Rect(x, y, 200, lineHeight), "Скорость:", labelStyle);
        float speedMps = rb.velocity.magnitude;
        float speedKph = speedMps * 3.6f;

        GUI.Label(new Rect(x + 200, y, 100, lineHeight), $"{speedMps:F1} м/с", valueStyle);
        y += lineHeight;

        GUI.Label(new Rect(x, y, 200, lineHeight), "Скорость (км/ч):", labelStyle);
        GUI.Label(new Rect(x + 200, y, 100, lineHeight), $"{speedKph:F0} км/ч", valueStyle);
        y += lineHeight + sectionSpacing;

        // ? ОБОРОТЫ ДВИГАТЕЛЯ
        if (kartEngine != null)
        {
            GUI.Label(new Rect(x, y, 200, lineHeight), "Обороты двигателя:", labelStyle);
            float rpm = kartEngine.CurrentRpm;

            // Меняем цвет в зависимости от оборотов
            GUIStyle rpmStyle = new GUIStyle(valueStyle);
            if (rpm > 7000)
                rpmStyle.normal.textColor = dangerColor;
            else if (rpm > 6000)
                rpmStyle.normal.textColor = warningColor;
            else
                rpmStyle.normal.textColor = normalColor;

            GUI.Label(new Rect(x + 200, y, 100, lineHeight), $"{rpm:F0} RPM", rpmStyle);
            y += lineHeight + sectionSpacing;
        }

        // ? СИЛА АЭРОДИНАМИЧЕСКОГО СОПРОТИВЛЕНИЯ
        if (kartAero != null)
        {
            GUI.Label(new Rect(x, y, 250, lineHeight), "Аэродинамическое сопротивление:", labelStyle);
            GUI.Label(new Rect(x + 250, y, 100, lineHeight), $"{dragForce:F0} N", valueStyle);
        }
        else
        {
            GUI.Label(new Rect(x, y, 250, lineHeight), "Аэродинамическое сопротивление:", labelStyle);
            GUI.Label(new Rect(x + 250, y, 100, lineHeight), "--- N", valueStyle);
        }
        y += lineHeight;

        // ? СИЛА ПРИЖИМА КРЫЛА
        if (kartAero != null)
        {
            GUI.Label(new Rect(x, y, 200, lineHeight), "Прижимная сила крыла:", labelStyle);
            GUI.Label(new Rect(x + 200, y, 100, lineHeight), $"{downforce:F0} N", valueStyle);
        }
        else
        {
            GUI.Label(new Rect(x, y, 200, lineHeight), "Прижимная сила крыла:", labelStyle);
            GUI.Label(new Rect(x + 200, y, 100, lineHeight), "--- N", valueStyle);
        }
        y += lineHeight + sectionSpacing;

        // ? СИЛЫ ПОДВЕСКИ (по колесам)
        GUI.Label(new Rect(x, y, 300, lineHeight), "СИЛЫ ПОДВЕСКИ:", labelStyle);
        y += lineHeight;

        string[] wheelNames = { "Перед-Лев", "Перед-Прав", "Зад-Лев", "Зад-Прав" };
        string[] wheelShort = { "FL", "FR", "RL", "RR" };

        for (int i = 0; i < 4; i++)
        {
            GUI.Label(new Rect(x, y, 80, lineHeight), wheelShort[i], labelStyle);
            GUI.Label(new Rect(x + 80, y, 120, lineHeight), $"{wheelNames[i]}", labelStyle);
            GUI.Label(new Rect(x + 200, y, 150, lineHeight), $"Сила: {suspensionForces[i]:F0} N", valueStyle);
            y += lineHeight;
        }
        y += sectionSpacing;

        // ? РАССТОЯНИЕ ДО ЗЕМЛИ
        GUI.Label(new Rect(x, y, 300, lineHeight), "РАССТОЯНИЕ ДО ЗЕМЛИ:", labelStyle);
        y += lineHeight;

        for (int i = 0; i < 4; i++)
        {
            GUI.Label(new Rect(x, y, 80, lineHeight), wheelShort[i], labelStyle);
            GUI.Label(new Rect(x + 80, y, 150, lineHeight), $"Дистанция: {wheelDistances[i]:F3} м", valueStyle);
            y += lineHeight;
        }
        y += sectionSpacing;

        // ? СТЕПЕНЬ СЖАТИЯ ПОДВЕСКИ
        GUI.Label(new Rect(x, y, 300, lineHeight), "СЖАТИЕ ПОДВЕСКИ:", labelStyle);
        y += lineHeight;

        for (int i = 0; i < 4; i++)
        {
            GUI.Label(new Rect(x, y, 80, lineHeight), wheelShort[i], labelStyle);
            GUI.Label(new Rect(x + 80, y, 150, lineHeight), $"Сжатие: {compressionValues[i]:F3} м", valueStyle);
            y += lineHeight;
        }
        y += sectionSpacing;

        // Разделительная линия
        GUI.Label(new Rect(x, y, windowWidth - 40, 1), "", GUI.skin.horizontalSlider);
        y += 20;

        // ? ВЫСОТА ЦЕНТРА МАСС
        GUI.Label(new Rect(x, y, 200, lineHeight), "Высота центра масс:", labelStyle);
        float comHeight = rb.worldCenterOfMass.y;
        GUI.Label(new Rect(x + 200, y, 100, lineHeight), $"{comHeight:F3} м", valueStyle);
        y += lineHeight;

        // Дополнительно: Ускорение
        GUI.Label(new Rect(x, y, 200, lineHeight), "Ускорение:", labelStyle);
        float acceleration = rb.velocity.magnitude > 0 ? Vector3.Dot(rb.velocity.normalized, rb.velocity) / Time.deltaTime : 0;
        GUI.Label(new Rect(x + 200, y, 100, lineHeight), $"{acceleration:F1} м/с?", valueStyle);
    }

    // Методы для обновления данных (должны вызываться из других скриптов)
    public void UpdateSuspensionData(int wheelIndex, float springForce, float damperForce,
                                     float totalForce, float distance, float compression)
    {
        if (wheelIndex >= 0 && wheelIndex < 4)
        {
            suspensionForces[wheelIndex] = totalForce;
            wheelDistances[wheelIndex] = distance;
            compressionValues[wheelIndex] = compression;
        }
    }

    public void UpdateAeroData(float drag, float wingDownforce)
    {
        dragForce = drag;
        downforce = wingDownforce;
    }
}