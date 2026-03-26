using UnityEngine;

public class SteeringBehaviors : MonoBehaviour
{
    public enum BehaviorType
    {
        Seek,
        Flee,
        Evade,
        Pursuit,
        Arrive,
        Wander,
        ObstacleAvoidance,
        WallAvoidance,
        Interpose,
        Hide,
        PathFollowing,
        OffsetPursuit
    }

    public BehaviorType currentBehavior;

    public Transform target;
    public Transform target2; // Para interpose
    public Transform[] path;
    public Vector3 offset;

    public float maxSpeed = 5f;
    public float maxForce = 10f;
    public float slowingRadius = 3f;

    private Vector3 velocity;
    private int pathIndex = 0;

    void Update()
    {
        Vector3 steering = Vector3.zero;

        switch (currentBehavior)
        {
            case BehaviorType.Seek:
                steering = Seek(target.position);
                break;

            case BehaviorType.Flee:
                steering = Flee(target.position);
                break;

            case BehaviorType.Pursuit:
                steering = Pursuit(target);
                break;

            case BehaviorType.Evade:
                steering = Evade(target);
                break;

            case BehaviorType.Arrive:
                steering = Arrive(target.position);
                break;

            case BehaviorType.Wander:
                steering = Wander();
                break;

            case BehaviorType.PathFollowing:
                steering = PathFollowing();
                break;

            case BehaviorType.OffsetPursuit:
                steering = OffsetPursuit(target, offset);
                break;

            case BehaviorType.Interpose:
                steering = Interpose(target, target2);
                break;

            case BehaviorType.Hide:
                steering = Hide(target);
                break;

            case BehaviorType.ObstacleAvoidance:
                steering = ObstacleAvoidance();
                break;

            case BehaviorType.WallAvoidance:
                steering = WallAvoidance();
                break;
        }

        steering = Vector3.ClampMagnitude(steering, maxForce);
        velocity = Vector3.ClampMagnitude(velocity + steering * Time.deltaTime, maxSpeed);

        transform.position += velocity * Time.deltaTime;

        if (velocity.magnitude > 0.1f)
            transform.forward = velocity.normalized;
    }

    // ------------------ BASICOS ------------------

    Vector3 Seek(Vector3 targetPos)
    {
        Vector3 desired = (targetPos - transform.position).normalized * maxSpeed;
        return desired - velocity;
    }

    Vector3 Flee(Vector3 targetPos)
    {
        Vector3 desired = (transform.position - targetPos).normalized * maxSpeed;
        return desired - velocity;
    }

    Vector3 Arrive(Vector3 targetPos)
    {
        Vector3 toTarget = targetPos - transform.position;
        float dist = toTarget.magnitude;

        if (dist < 0.1f) return Vector3.zero;

        float speed = maxSpeed * (dist / slowingRadius);
        speed = Mathf.Min(speed, maxSpeed);

        Vector3 desired = toTarget.normalized * speed;
        return desired - velocity;
    }

    // ------------------ AVANZADOS ------------------

    Vector3 Pursuit(Transform target)
    {
        Vector3 toTarget = target.position - transform.position;
        float relativeHeading = Vector3.Dot(transform.forward, target.forward);

        float prediction = toTarget.magnitude / maxSpeed;
        Vector3 futurePos = target.position + target.forward * prediction;

        return Seek(futurePos);
    }

    Vector3 Evade(Transform target)
    {
        Vector3 toTarget = target.position - transform.position;
        float prediction = toTarget.magnitude / maxSpeed;
        Vector3 futurePos = target.position + target.forward * prediction;

        return Flee(futurePos);
    }

    // ------------------ WANDER ------------------

    Vector3 wanderTarget;

    Vector3 Wander()
    {
        float radius = 2f;
        float distance = 3f;
        float jitter = 0.2f;

        wanderTarget += new Vector3(Random.Range(-1f, 1f) * jitter, 0, Random.Range(-1f, 1f) * jitter);
        wanderTarget = wanderTarget.normalized * radius;

        Vector3 targetLocal = wanderTarget + new Vector3(0, 0, distance);
        Vector3 targetWorld = transform.TransformPoint(targetLocal);

        return Seek(targetWorld);
    }

    // ------------------ PATH ------------------

    Vector3 PathFollowing()
    {
        if (path.Length == 0) return Vector3.zero;

        if (Vector3.Distance(transform.position, path[pathIndex].position) < 1f)
        {
            pathIndex = (pathIndex + 1) % path.Length;
        }

        return Seek(path[pathIndex].position);
    }

    // ------------------ OFFSET ------------------

    Vector3 OffsetPursuit(Transform leader, Vector3 offset)
    {
        Vector3 worldOffset = leader.TransformPoint(offset);
        return Seek(worldOffset);
    }

    // ------------------ INTERPOSE ------------------

    Vector3 Interpose(Transform a, Transform b)
    {
        Vector3 midPoint = (a.position + b.position) / 2;
        return Seek(midPoint);
    }

    // ------------------ HIDE ------------------

    Vector3 Hide(Transform hunter)
    {
        GameObject[] obstacles = GameObject.FindGameObjectsWithTag("Obstacle");

        float closestDist = Mathf.Infinity;
        Vector3 bestHidingSpot = Vector3.zero;

        foreach (GameObject obs in obstacles)
        {
            Vector3 dir = (obs.transform.position - hunter.position).normalized;
            Vector3 hidingSpot = obs.transform.position + dir * 2f;

            float dist = Vector3.Distance(transform.position, hidingSpot);

            if (dist < closestDist)
            {
                closestDist = dist;
                bestHidingSpot = hidingSpot;
            }
        }

        return Arrive(bestHidingSpot);
    }

    // ------------------ OBSTACLE ------------------

    Vector3 ObstacleAvoidance()
    {
        RaycastHit hit;
        if (Physics.Raycast(transform.position, transform.forward, out hit, 3f))
        {
            return hit.normal * maxForce;
        }
        return Vector3.zero;
    }

    // ------------------ WALL ------------------

    Vector3 WallAvoidance()
    {
        RaycastHit hit;
        Vector3 dir = transform.forward;

        if (Physics.Raycast(transform.position, dir, out hit, 2f))
        {
            return hit.normal * maxForce;
        }
        return Vector3.zero;
    }
}