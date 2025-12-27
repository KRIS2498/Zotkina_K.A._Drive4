using UnityEngine;

public class KartAero : MonoBehaviour
{
    [Header("Aero Drag")]
    [SerializeField] private float airDensity = 1.225f;
    [SerializeField] private float dragCoefficient = 0.9f; // Cx
    [SerializeField] private float frontalArea = 0.6f;     // A (м?)

    private Rigidbody rb;

    [Header("Rear Wing")]
    [SerializeField] private Transform rearWing;
    [SerializeField] private float wingArea = 0.4f; // м?
    [SerializeField] private float liftCoefficientSlope = 0.05f; // k
    [SerializeField] private float wingAngleDeg = 10f; // угол атаки

    [Header("Ground Effect - Speed Dependent")]
    [SerializeField] private float groundEffectStrength = 1000f;
    [SerializeField] private float groundRayLength = 0.5f;
    [SerializeField] private float minSpeedForGroundEffect = 3f; // м/с - НАСТРАИВАЕТСЯ ЗДЕСЬ!
    [SerializeField] private float maxSpeedForFullEffect = 15f; // м/с
    [SerializeField] private LayerMask groundLayer = -1;

    public float CurrentDragForce { get; private set; }
    public float CurrentDownforce { get; private set; }
    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        ApplyDrag();
        ApplyWingDownforce();
        ApplyGroundEffect();
    }

    private void ApplyDrag()
    {
        Vector3 v = rb.velocity;
        float speed = v.magnitude;

        if (speed < 0.01f)
            return;

        float dragForce = 0.5f * airDensity * dragCoefficient * frontalArea * speed * speed;

        Vector3 drag = -v.normalized * dragForce;

        rb.AddForce(drag, ForceMode.Force);

        KartTelemetry telemetry = FindObjectOfType<KartTelemetry>();
        if (telemetry != null)
        {
            telemetry.UpdateAeroData(dragForce, CurrentDownforce);
        }
    }

    private void ApplyWingDownforce()
    {
        if (rearWing == null) return;

        float speed = rb.velocity.magnitude;
        if (speed < 0.01f) return;

        float alphaRad = wingAngleDeg * Mathf.Deg2Rad;
        float Cl = liftCoefficientSlope * alphaRad;

        float downforce = 0.5f * airDensity * Cl * wingArea * speed * speed;

        Vector3 force = -transform.up * downforce;

        rb.AddForceAtPosition(force, rearWing.position, ForceMode.Force);

        KartTelemetry telemetry = FindObjectOfType<KartTelemetry>();
        if (telemetry != null)
        {
            telemetry.UpdateAeroData(CurrentDragForce, downforce);
        }
    }

    private void ApplyGroundEffect()
    {
        float speed = rb.velocity.magnitude;

        // Эффект земли работает только на достаточной скорости
        if (speed < minSpeedForGroundEffect) return;

        RaycastHit hit;
        if (Physics.Raycast(transform.position, -transform.up, out hit, groundRayLength, groundLayer))
        {
            float h = hit.distance;

            // МИНИМАЛЬНАЯ ВЫСОТА для избежания бесконечной силы
            h = Mathf.Max(h, 0.3f); // Не менее 30см!

            // Коэффициент зависимости от скорости (0..1)
            float speedFactor = Mathf.Clamp01(
                (speed - minSpeedForGroundEffect) /
                (maxSpeedForFullEffect - minSpeedForGroundEffect)
            );

            // ПЛАВНОЕ нарастание (квадратичное)
            speedFactor = speedFactor * speedFactor;

            // МАКСИМАЛЬНАЯ СИЛА = вес машины * 1.5
            float maxForce = rb.mass * 9.81f * 1.5f; // ~2200N для 150кг

            // Сила эффекта земли
            float geForce = (groundEffectStrength / (h * h)) * speedFactor; // 1/h? вместо 1/h

            // Жесткое ограничение
            geForce = Mathf.Min(geForce, maxForce);

            // Минимальная сила
            geForce = Mathf.Max(geForce, 0f);

            Vector3 force = -transform.up * geForce;
            rb.AddForce(force, ForceMode.Force);
        }
    }
}