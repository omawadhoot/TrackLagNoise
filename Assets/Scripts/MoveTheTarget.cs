using UnityEngine;

public class MoveTheTarget : MonoBehaviour
{
    public float trialDuration = 10f;
    public float speed = 1.0f;
    [Range(0.1f, 1f)] public float amplitude = 1f;

    [SerializeField] private Camera cam;
    
    //[SerializeField] private bool autoStartForTesting = true;

    // Other scripts (logger, manager) read these
    public event System.Action TrialEnded;
    public bool IsTrialRunning { get; private set; }
    public Vector3 TargetPosition { get; private set; }
    public float OffsetX { get; private set; }
    public float OffsetY { get; private set; }

    private float halfHeight, halfWidth, radius;
    private float trialTimer;

    void Start()
    {
        if (cam == null) cam = Camera.main;
    }

    public void StartNewTrial()
    {
        trialTimer = 0f;
        OffsetX = Random.Range(0f, 9999f);
        OffsetY = Random.Range(0f, 9999f);

        // roaming box: computed once per trial
        radius     = transform.localScale.x * 0.5f;
        halfHeight = (cam.orthographicSize - radius) * amplitude;
        halfWidth  = (cam.orthographicSize * cam.aspect - radius) * amplitude;

        IsTrialRunning = true;
        UpdatePosition();
    }

    public void StopTrial()
    {
        if (!IsTrialRunning) return;
        
        IsTrialRunning = false;
        TrialEnded?.Invoke();
    }

    void Update()
    {
        if (!IsTrialRunning) return;

        trialTimer += Time.deltaTime;
        if (trialTimer >= trialDuration)
        {
            IsTrialRunning = false;
            TrialEnded?.Invoke();
            return;
        }

        UpdatePosition();
    }

    void UpdatePosition()
    {
        float t = trialTimer * speed;

        // raw 0..1 noise, no remapping here
        float nx = Mathf.PerlinNoise(t + OffsetX, 0.5f);
        float ny = Mathf.PerlinNoise(t + OffsetY, 0.5f);

        // Lerp turns 0..1 into -half..+half, centered on the camera
        float x = cam.transform.position.x + Mathf.Lerp(-halfWidth,  halfWidth,  nx);
        float y = cam.transform.position.y + Mathf.Lerp(-halfHeight, halfHeight, ny);

        TargetPosition = new Vector3(x, y, transform.position.z);
        transform.position = TargetPosition;
    }
}