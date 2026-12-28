using UnityEngine;

namespace Oil.World
{
    /// <summary>A person on stage. Animates the model's separate limbs directly.</summary>
    public class Figure : MonoBehaviour
    {
        private Transform body, head, armLeft, armRight, legLeft, legRight;
        private Quaternion headRest, armLeftRest, armRightRest, legLeftRest, legRightRest;
        private Vector3 lastPosition;
        private Quaternion facing;
        private float stride, swing, talk, offset;
        private string pose = "stand";
        private Figure leader;

        public Vector3? WalkTarget { get; private set; }
        public float WalkSpeed { get; set; } = 2.2f;
        public bool Limping { get; set; }

        public static Figure Spawn(ArtLibrary art, string model, Transform parent, Vector3 position)
        {
            GameObject made = art.Spawn(model, parent);
            var figure = made.AddComponent<Figure>();
            made.transform.position = position;
            made.transform.rotation = Quaternion.Euler(0, 180, 0);
            figure.Find();
            return figure;
        }

        private void Find()
        {
            foreach (Transform part in GetComponentsInChildren<Transform>())
            {
                switch (part.name)
                {
                    case "head": head = part; break;
                    case "arm_l": armLeft = part; break;
                    case "arm_r": armRight = part; break;
                    case "leg_l": legLeft = part; break;
                    case "leg_r": legRight = part; break;
                    case "model": body = part; break;
                }
            }
            headRest = head.localRotation;
            armLeftRest = armLeft.localRotation;
            armRightRest = armRight.localRotation;
            legLeftRest = legLeft.localRotation;
            legRightRest = legRight.localRotation;
            lastPosition = transform.position;
            facing = transform.rotation;
            offset = Mathf.Abs(name.GetHashCode() % 100);
        }

        public void WalkTo(Vector3 target) => WalkTarget = target;

        public void Stop() => WalkTarget = null;

        /// <summary>Keeps a step behind someone.</summary>
        public void Follow(Figure other) => leader = other;

        public void Face(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0;
            if (direction.sqrMagnitude > 0.01f) facing = Quaternion.LookRotation(direction);
        }

        public void Talk() => talk = 1.2f;

        /// <summary>stand, sit, kneel or down.</summary>
        public void Pose(string value)
        {
            pose = value;
            WalkTarget = null;
        }

        private void Update()
        {
            if (leader != null)
            {
                Vector3 gap = leader.transform.position - transform.position;
                gap.y = 0;
                if (gap.magnitude > 1.7f) WalkTo(transform.position + gap - gap.normalized * 1.2f);
            }
            if (WalkTarget is Vector3 target)
            {
                Face(target);
                transform.position = Vector3.MoveTowards(transform.position, target, WalkSpeed * Time.deltaTime);
                if ((transform.position - target).sqrMagnitude < 0.001f) WalkTarget = null;
            }
            transform.rotation = Quaternion.Slerp(transform.rotation, facing, 1 - Mathf.Exp(-10 * Time.deltaTime));

            float moved = (transform.position - lastPosition).magnitude;
            lastPosition = transform.position;
            bool walking = moved > 0.0005f;
            stride += moved * 3.6f;
            swing = Mathf.MoveTowards(swing, walking ? 1 : 0, Time.deltaTime * 6);
            talk = Mathf.Max(0, talk - Time.deltaTime);

            float step = Mathf.Sin(stride) * 32f * swing;
            float breath = Mathf.Sin(Time.time * 1.6f + offset) * 1.5f;
            float gesture = Mathf.Sin(Time.time * 7f) * 22f * Mathf.Clamp01(talk);
            float legLift = 0, armLift = 0, tilt = 0, drop = 0;
            if (pose == "sit") { legLift = -80; drop = -0.4f; armLift = -25; }
            if (pose == "kneel") { legLift = 60; drop = -0.42f; tilt = 8; armLift = -40; }
            if (pose == "down") { tilt = 86; drop = 0.14f; }

            // Turn limbs about the figure's own left-right axis, whatever axes the importer left them with.
            Turn(legLeft, legLeftRest, step + legLift);
            Turn(legRight, legRightRest, -step * (Limping ? 0.35f : 1f) + legLift);
            Turn(armLeft, armLeftRest, -step * 0.8f + breath + armLift);
            Turn(armRight, armRightRest, step * 0.8f - breath + armLift - Mathf.Abs(gesture) * 1.6f);
            Turn(head, headRest, breath * 0.6f + gesture * 0.15f);
            float limp = Limping ? Mathf.Abs(Mathf.Sin(stride)) * 0.05f * swing : 0;
            body.parent.localScale = Vector3.one;
            Vector3 position = transform.position;
            position.y = Mathf.Lerp(position.y, drop - limp, 1 - Mathf.Exp(-8 * Time.deltaTime));
            transform.position = position;
            lastPosition.y = position.y;
            if (WalkTarget is Vector3 going) WalkTarget = new Vector3(going.x, position.y, going.z);
            if (tilt != 0) transform.rotation = facing * Quaternion.Euler(tilt, 0, 0);
        }

        private void Turn(Transform part, Quaternion rest, float degrees)
        {
            part.localRotation = rest;
            part.rotation = Quaternion.AngleAxis(degrees, transform.right) * part.rotation;
        }
    }
}
