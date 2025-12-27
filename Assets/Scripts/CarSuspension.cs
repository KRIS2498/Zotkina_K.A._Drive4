using UnityEngine;

public class CarSuspension : MonoBehaviour
{
    [Header("Suspension Points")]
    [SerializeField] private Transform fl;     // Переднее левое крепление подвески
    [SerializeField] private Transform fr;     // Переднее правое
    [SerializeField] private Transform rl;     // Заднее левое
    [SerializeField] private Transform rr;     // Заднее правое

    [Header("Suspension Settings - OPTIMIZED")]
    [SerializeField] private float restLength = 0.3f;       // Длина подвески в покое
    [SerializeField] private float springTravel = 0.15f;    // Ход пружины
    [SerializeField] private float springStiffness = 8000f; // Жёсткость пружины (N/m)
    [SerializeField] private float damperStiffness = 1200f; // Коэффициент демпфера
    [SerializeField] private float wheelRadius = 0.35f;     // Радиус колеса

    [Header("Debug")]
    [SerializeField] private bool debugMode = true;         // Включить/выключить логи

    [Header("Anti-Roll Bar")]
    [SerializeField] private float frontAntiRollStiffness = 8000f; // жёсткость переднего ARB
    [SerializeField] private float rearAntiRollStiffness = 6000f; // жёсткость заднего ARB

    private Rigidbody rb;
    private float lastFLcompression;
    private float lastFRcompression;
    private float lastRLcompression;
    private float lastRRcompression;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();

        if (debugMode)
        {
            Debug.Log("=== CarSuspension Initialized ===");
            Debug.Log($"Mass: {rb.mass}kg, Weight: {rb.mass * 9.81f}N");
            Debug.Log($"Weight per wheel: {(rb.mass * 9.81f) / 4f:N0}N");
        }
    }

    private void FixedUpdate()
    {
        // 1) симулируем подвески
        SimulateWheel(fl, ref lastFLcompression);
        SimulateWheel(fr, ref lastFRcompression);
        SimulateWheel(rl, ref lastRLcompression);
        SimulateWheel(rr, ref lastRRcompression);

        // 2) применяем анти-ролл силы
        ApplyAntiRollBars();
    }

    /// <summary>
    /// Вычисляет и применяет силы анти-ролла для передней и задней оси.
    /// </summary>
    private void ApplyAntiRollBars()
    {
        if (!debugMode) return;

        // Передняя ось
        float frontDiff = lastFLcompression - lastFRcompression;
        float frontForce = frontDiff * frontAntiRollStiffness;

        if (lastFLcompression > -0.0001f)
            rb.AddForceAtPosition(-transform.up * frontForce, fl.position, ForceMode.Force);
        if (lastFRcompression > -0.0001f)
            rb.AddForceAtPosition(transform.up * frontForce, fr.position, ForceMode.Force);

        // Задняя ось
        float rearDiff = lastRLcompression - lastRRcompression;
        float rearForce = rearDiff * rearAntiRollStiffness;

        if (lastRLcompression > -0.0001f)
            rb.AddForceAtPosition(-transform.up * rearForce, rl.position, ForceMode.Force);
        if (lastRRcompression > -0.0001f)
            rb.AddForceAtPosition(transform.up * rearForce, rr.position, ForceMode.Force);
    }

    private void SimulateWheel(Transform pivot, ref float lastCompression)
    {
        if (pivot == null) return;

        Vector3 origin = pivot.position;
        Vector3 direction = Vector3.down;
        float rayLength = 1.5f;

        if (debugMode)
        {
            Debug.DrawRay(origin, direction * rayLength, Color.blue, Time.fixedDeltaTime);
        }

        RaycastHit hit;
        if (Physics.Raycast(origin, direction, out hit, rayLength))
        {
            // 1. Высота поверхности
            float groundHeight = hit.point.y;

            // 2. Где должен быть низ колеса
            float wheelBottomHeight = groundHeight + 0.02f;

            // 3. Где должен быть центр колеса
            float wheelCenterHeight = wheelBottomHeight + wheelRadius;

            // 4. Текущая длина подвески
            float currentLength = origin.y - wheelCenterHeight;

            // 5. Ограничиваем ход
            float minLength = restLength - springTravel;
            float maxLength = restLength + springTravel;
            currentLength = Mathf.Clamp(currentLength, minLength, maxLength);

            // 6. Сжатие (положительное = сжата)
            float compression = restLength - currentLength;

            // 7. Скорость сжатия (ограниченная)
            float maxVelocity = 10f;
            float compressionVelocity = (compression - lastCompression) / Time.fixedDeltaTime;
            compressionVelocity = Mathf.Clamp(compressionVelocity, -maxVelocity, maxVelocity);

            // 8. Сила пружины (F = k * x)
            float springForce = compression * springStiffness;

            // 9. Сила демпфера (F = c * v)
            float damperForce = compressionVelocity * damperStiffness;

            // 10. Вес на колесо (БАЗОВАЯ СИЛА)
            float weightPerWheel = (rb.mass * 9.81f) / 4f;

            // 11. Итоговая сила
            // Формула: Total = Вес + Пружина - Демпфер
            float totalForce = weightPerWheel + springForce - damperForce;

            // 12. ОГРАНИЧЕНИЯ СИЛЫ (ключевое!)
            // Не меньше 50% веса, не больше 300% веса
            float minForce = weightPerWheel * 0.5f;
            float maxForce = weightPerWheel * 3.0f;
            totalForce = Mathf.Clamp(totalForce, minForce, maxForce);

            lastCompression = compression;

            // 13. Применяем силу ВВЕРХ
            Vector3 force = Vector3.up * totalForce;
            rb.AddForceAtPosition(force, pivot.position, ForceMode.Force);

            if (debugMode)
            {
                Debug.Log($"{pivot.name}: Total={totalForce:F0}N " +
                         $"(Weight={weightPerWheel:F0}, Spring={springForce:F0}, " +
                         $"{compression:F3}m, Damp={damperForce:F0})");
            }

            KartTelemetry telemetry = FindObjectOfType<KartTelemetry>();
            if (telemetry != null)
            {
                int wheelIndex = GetWheelIndex(pivot); // Нужно создать этот метод
                telemetry.UpdateSuspensionData(wheelIndex, springForce, damperForce,
                                               totalForce, hit.distance, compression);
            }
        }
        else
        {
            lastCompression = 0f;
            if (debugMode) Debug.LogWarning($"{pivot.name}: В ВОЗДУХЕ!");
        }
    }

    private int GetWheelIndex(Transform pivot)
    {
        if (pivot == fl) return 0;
        if (pivot == fr) return 1;
        if (pivot == rl) return 2;
        if (pivot == rr) return 3;
        return -1;
    }

    // Вспомогательный метод для визуализации в редакторе
    private void OnDrawGizmosSelected()
    {
        if (!debugMode || !Application.isPlaying) return;

        DrawWheelInfo(fl, lastFLcompression);
        DrawWheelInfo(fr, lastFRcompression);
        DrawWheelInfo(rl, lastRLcompression);
        DrawWheelInfo(rr, lastRRcompression);
    }

    private void DrawWheelInfo(Transform pivot, float compression)
    {
        if (pivot == null) return;

        // Рисуем сферу в точке подвески
        Gizmos.color = Color.red;
        Gizmos.DrawSphere(pivot.position, 0.05f);

        // Текст с информацией
        UnityEditor.Handles.Label(pivot.position + Vector3.up * 0.1f,
            $"C: {compression:F2}\nPos: {pivot.position.y:F2}");
    }
}