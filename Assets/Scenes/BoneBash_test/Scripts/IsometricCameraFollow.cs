using UnityEngine;

[ExecuteAlways]
public class IsometricCameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public string    targetName = "turkiz necro";

    [Header("Camera Position")]
    [Tooltip("מרחק אופקי מהדמות")]
    [Range(1f, 20f)]  public float distance     = 6f;

    [Tooltip("גובה מעל הדמות")]
    [Range(1f, 20f)]  public float height       = 5f;

    [Tooltip("היסט צידי (חיובי = ימינה)")]
    [Range(-10f, 10f)] public float sideOffset  = 0f;

    [Header("Look Settings")]
    [Tooltip("גובה הנקודה אליה מסתכלת המצלמה")]
    [Range(0f, 5f)] public float lookHeight = 1.5f;

    [Tooltip("כיוון אופקי (סיבוב סביב הדמות)")]
    [Range(-180f, 180f)] public float yawAngle = 0f;

    [Header("Smoothing")]
    [Range(0f, 30f)] public float smoothSpeed = 8f;

    [Tooltip("מצלמה אורתוגרפית (איזומטרית אמיתית)")]
    public bool orthographic = false;
    [Range(2f, 15f)] public float orthoSize = 6f;

    Camera _cam;

    void OnEnable()
    {
        _cam = GetComponent<Camera>();
        TryFindTarget();
    }

    void TryFindTarget()
    {
        if (target == null && !string.IsNullOrEmpty(targetName))
        {
            GameObject go = GameObject.Find(targetName);
            if (go != null) target = go.transform;
        }
    }

    void LateUpdate()
    {
        if (_cam != null)
        {
            _cam.orthographic = orthographic;
            if (orthographic) _cam.orthographicSize = orthoSize;
        }

        TryFindTarget();
        if (target == null) return;

        // Calculate position
        Quaternion yaw = Quaternion.Euler(0f, yawAngle, 0f);
        Vector3 backDir = yaw * Vector3.back;
        Vector3 desiredPos = target.position
                           + backDir * distance
                           + Vector3.up * height
                           + yaw * Vector3.right * sideOffset;

        if (Application.isPlaying)
            transform.position = Vector3.Lerp(transform.position, desiredPos, smoothSpeed * Time.deltaTime);
        else
            transform.position = desiredPos;

        transform.LookAt(target.position + Vector3.up * lookHeight);
    }
}
