using System.Collections.Generic;
using UnityEngine;

namespace Oil.World
{
    /// <summary>A person on stage. Turns the model's limbs directly: separate blocks, or the bones of a skeleton,
    /// which also bends at the elbows, knees and ankles.</summary>
    public class Figure : MonoBehaviour
    {
        private Transform body, head, armLeft, armRight, legLeft, legRight;
        private Transform spine, foreLeft, foreRight, handRight, shinLeft, shinRight, footLeft, footRight;
        private Quaternion spineRest, foreLeftRest, foreRightRest, shinLeftRest, shinRightRest, footLeftRest, footRightRest;
        private bool jointed;
        private Quaternion headRest, armLeftRest, armRightRest, legLeftRest, legRightRest;
        private Vector3 lastPosition;
        private Quaternion facing;
        private float stride, swing, talk, offset, height, reach, reachTo;
        private bool falling;
        private string pose = "stand";
        private Figure leader;
        private Figure carrier;
        private GameObject held;
        private bool heldAsTool;
        private float rightAngle;
        private float act = 1;
        private string motion = "";

        private static readonly HashSet<string> Tools = new HashSet<string> { "pickaxe", "shovel", "stake" };
        private const float ActSeconds = 0.5f;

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
                    case "spine": spine = part; break;
                    case "fore_l": foreLeft = part; break;
                    case "fore_r": foreRight = part; break;
                    case "hand_r": handRight = part; break;
                    case "shin_l": shinLeft = part; break;
                    case "shin_r": shinRight = part; break;
                    case "foot_l": footLeft = part; break;
                    case "foot_r": footRight = part; break;
                }
            }
            headRest = head.localRotation;
            armLeftRest = armLeft.localRotation;
            armRightRest = armRight.localRotation;
            legLeftRest = legLeft.localRotation;
            legRightRest = legRight.localRotation;
            jointed = foreLeft != null;
            if (jointed)
            {
                spineRest = spine.localRotation;
                foreLeftRest = foreLeft.localRotation;
                foreRightRest = foreRight.localRotation;
                shinLeftRest = shinLeft.localRotation;
                shinRightRest = shinRight.localRotation;
                footLeftRest = footLeft.localRotation;
                footRightRest = footRight.localRotation;
            }
            lastPosition = transform.position;
            facing = transform.rotation;
            offset = Mathf.Abs(name.GetHashCode() % 100);
        }

        public void WalkTo(Vector3 target)
        {
            WalkTarget = target;
            falling = false;
            height = 0;
        }

        /// <summary>Goes up something at a place, facing away from the camera, with one hand above the other.</summary>
        /// <param name="side">-1 or 1, for the hand that is higher.</param>
        public void Climb(Vector3 place, float metres, int side)
        {
            if (pose != "climb") Pose("climb");
            WalkTarget = place;
            height = metres;
            reachTo = side;
        }

        /// <summary>Drops from wherever they are and lands lying down.</summary>
        public void Fall(Vector3 target)
        {
            Pose("down");
            Face(target);
            WalkTarget = target;
            falling = true;
        }

        public void Stop() => WalkTarget = null;

        /// <summary>Keeps a step behind someone.</summary>
        public void Follow(Figure other) => leader = other;

        public void Face(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0;
            if (direction.sqrMagnitude > 0.01f) facing = Quaternion.LookRotation(direction);
        }

        /// <summary>In the middle of a swing, a turn of a wheel, or reaching for something.</summary>
        public bool Busy => act < 1;
        public float Height => height;
        public GameObject Held => held;

        /// <summary>strike, dig, turn, or anything else to reach out.</summary>
        public void Act(string how)
        {
            motion = how;
            act = 0;
        }

        /// <summary>Takes something in the hands. Null lets go of it where it is.</summary>
        public void Hold(GameObject thing)
        {
            held = thing;
            heldAsTool = thing != null && Tools.Contains(thing.name);
        }

        /// <summary>Is picked up by someone, or put down with null.</summary>
        public void CarriedBy(Figure other)
        {
            carrier = other;
            WalkTarget = null;
            leader = null;
            if (other != null) other.carrying = true;
            else
            {
                foreach (Figure figure in transform.parent.GetComponentsInChildren<Figure>()) figure.carrying = false;
                transform.rotation = facing;
            }
        }

        private bool carrying;

        public void Talk() => talk = 1.2f;

        /// <summary>stand, sit, kneel, down or climb.</summary>
        public void Pose(string value)
        {
            pose = value;
            WalkTarget = null;
            falling = false;
            height = 0;
        }

        /// <summary>Where the hands are, once the limbs have moved.</summary>
        private void LateUpdate()
        {
            if (carrier != null)
            {
                Transform by = carrier.transform;
                transform.rotation = Quaternion.LookRotation(Vector3.up, by.right);
                transform.position = by.position + by.forward * 0.38f + Vector3.up * 1.05f - by.right * 0.55f;
                lastPosition = transform.position;
            }
            if (held == null) return;
            if (pose == "down")
                held.transform.SetPositionAndRotation(transform.position + facing * Vector3.forward * 2.1f + Vector3.up * -0.1f, facing);
            else if (heldAsTool)
            {
                Quaternion arm = Quaternion.AngleAxis(rightAngle, transform.right);
                Quaternion turn = Quaternion.AngleAxis(rightAngle + 90, transform.right) * transform.rotation;
                Vector3 grip = jointed ? handRight.position - arm * transform.up * 0.08f : armRight.position - arm * transform.up * 0.55f;
                held.transform.SetPositionAndRotation(grip - turn * Vector3.up * 0.2f, turn);
            }
            else held.transform.SetPositionAndRotation(transform.position + transform.forward * 0.42f + Vector3.up * 0.95f, transform.rotation);
        }

        private void Update()
        {
            if (carrier != null)
            {
                Turn(legLeft, legLeftRest, -45);
                Turn(legRight, legRightRest, -55);
                Turn(armLeft, armLeftRest, -20);
                Turn(armRight, armRightRest, -20);
                if (jointed) Bend(-25, -25, 60, 65, 0, 0);
                return;
            }
            if (leader != null)
            {
                Vector3 gap = leader.transform.position - transform.position;
                gap.y = 0;
                if (gap.magnitude > 1.7f) WalkTo(transform.position + gap - gap.normalized * 1.2f);
            }
            if (WalkTarget is Vector3 target)
            {
                if (pose == "climb") facing = Quaternion.identity;
                else Face(target);
                transform.position = Vector3.MoveTowards(transform.position, target, (falling ? 6f : WalkSpeed) * Time.deltaTime);
                if ((transform.position - target).sqrMagnitude < 0.001f) WalkTarget = null;
            }
            transform.rotation = Quaternion.Slerp(transform.rotation, facing, 1 - Mathf.Exp(-10 * Time.deltaTime));

            float moved = (transform.position - lastPosition).magnitude;
            lastPosition = transform.position;
            bool walking = moved > 0.0005f;
            stride += moved * 3.6f;
            swing = Mathf.MoveTowards(swing, walking ? 1 : 0, Time.deltaTime * 6);
            talk = Mathf.Max(0, talk - Time.deltaTime);

            float step = Mathf.Sin(stride) * (jointed ? 26f : 32f) * swing;
            float breath = Mathf.Sin(Time.time * 1.6f + offset) * 1.5f;
            float gesture = Mathf.Sin(Time.time * 7f) * 22f * Mathf.Clamp01(talk);
            float legLift = 0, armLift = 0, tilt = 0, drop = 0;
            if (pose == "sit") { legLift = -80; drop = -0.4f; armLift = -25; }
            if (pose == "kneel") { legLift = jointed ? -5 : 60; drop = -0.42f; tilt = 8; armLift = -40; }
            reach = Mathf.MoveTowards(reach, pose == "climb" ? reachTo : 0, Time.deltaTime * 9);
            if (pose == "climb") { step = 0; armLift = -140; }
            // Dragging along the ground, hand over hand.
            if (pose == "down") { tilt = 86; drop = 0.14f; if (!falling) armLift = -150 * swing; }
            if (held != null && pose != "down") armLift = heldAsTool ? 0 : -70;
            if (carrying) armLift = -75;
            float right = armLift, left = armLift;
            if (heldAsTool && pose != "down") right = -35;
            if (act < 1)
            {
                act = Mathf.Min(1, act + Time.deltaTime / ActSeconds);
                float arc = Mathf.Sin(act * Mathf.PI);
                if (motion == "strike") right = act < 0.6f ? Mathf.Lerp(-35, -165, act / 0.6f) : Mathf.Lerp(-165, -15, (act - 0.6f) / 0.4f);
                else if (motion == "dig") right = left = -30 - 60 * arc;
                else if (motion == "turn") { right = -85 - 35 * Mathf.Sin(act * 2 * Mathf.PI); left = -85 + 35 * Mathf.Sin(act * 2 * Mathf.PI); }
                else right = left = Mathf.Lerp(right, -85, arc);
                step = 0;
            }

            float elbowRight = 0, elbowLeft = 0;
            if (jointed)
            {
                // Lifting an arm forward bends it, except to swing a tool, climb or crawl.
                elbowLeft = Elbow(ref left);
                elbowRight = heldAsTool ? 0 : Elbow(ref right);
                if (pose == "climb") { elbowLeft = -30 + 25 * reach; elbowRight = -30 - 25 * reach; }
                if (swing > 0 && armLift == 0) { elbowLeft -= 14 * swing * (1 + Mathf.Sin(stride)); if (!heldAsTool) elbowRight -= 14 * swing * (1 - Mathf.Sin(stride)); }
            }

            // Turn limbs about the figure's own left-right axis, whatever axes the importer left them with.
            Turn(legLeft, legLeftRest, step + legLift - 28 * Mathf.Max(0, reach));
            Turn(legRight, legRightRest, -step * (Limping ? 0.35f : 1f) + legLift - 28 * Mathf.Max(0, -reach));
            Turn(armLeft, armLeftRest, -step * 0.8f + breath + left + 24 * reach);
            rightAngle = step * (heldAsTool ? 0.3f : 0.8f) - breath + right - 24 * reach - Mathf.Abs(gesture) * 1.6f;
            Turn(armRight, armRightRest, rightAngle);
            Turn(head, headRest, breath * 0.6f + gesture * 0.15f);
            if (jointed)
            {
                // The leg coming forward folds at the knee, and the foot stays near level.
                float forward = -Mathf.Cos(stride) * swing;
                float kneeLeft = 4 + 46 * Mathf.Max(0, forward), kneeRight = (4 + 46 * Mathf.Max(0, -forward)) * (Limping ? 0.4f : 1f);
                if (pose == "sit") kneeLeft = kneeRight = 78;
                else if (pose == "kneel") kneeLeft = kneeRight = 92;
                else if (pose == "climb") { kneeLeft = 12 + 50 * Mathf.Max(0, reach); kneeRight = 12 + 50 * Mathf.Max(0, -reach); }
                else if (pose == "down") { kneeLeft = 10 + 20 * swing * (1 + Mathf.Sin(stride)); kneeRight = 10; }
                float level = pose == "stand" ? -0.6f : pose == "kneel" ? -0.35f : 0;
                float ankleLeft = level * (pose == "kneel" ? -kneeLeft : step + kneeLeft - 4), ankleRight = level * (pose == "kneel" ? -kneeRight : -step + kneeRight - 4);
                Turn(spine, spineRest, breath * 0.3f + (act < 1 && motion == "strike" ? 14 * Mathf.Sin(act * Mathf.PI) : 0) + (WalkSpeed > 3 ? 7 * swing : 0));
                // The arms and head hang from the spine, so they are turned again after it.
                Turn(armLeft, armLeftRest, -step * 0.8f + breath + left + 24 * reach);
                Turn(armRight, armRightRest, rightAngle);
                Turn(head, headRest, breath * 0.6f + gesture * 0.15f);
                Bend(elbowLeft, elbowRight - Mathf.Abs(gesture) * 1.2f, kneeLeft, kneeRight, ankleLeft, ankleRight);
                drop -= 0.05f * Mathf.Pow(Mathf.Sin(stride), 2) * swing;
            }
            float limp = Limping ? Mathf.Abs(Mathf.Sin(stride)) * 0.05f * swing : 0;
            body.parent.localScale = Vector3.one;
            Vector3 position = transform.position;
            position.y = Mathf.Lerp(position.y, height + drop - limp, 1 - Mathf.Exp(-8 * Time.deltaTime));
            transform.position = position;
            lastPosition.y = position.y;
            if (WalkTarget is Vector3 going) WalkTarget = new Vector3(going.x, position.y, going.z);
            if (tilt != 0) transform.rotation = facing * Quaternion.Euler(tilt, 0, 0);
        }

        /// <summary>Shares a forward lift between shoulder and elbow, and returns the elbow's part.</summary>
        private static float Elbow(ref float lift)
        {
            if (lift > -20 || lift < -100) return -10;
            float elbow = lift * 0.8f;
            lift *= 0.45f;
            return elbow;
        }

        private void Bend(float elbowLeft, float elbowRight, float kneeLeft, float kneeRight, float ankleLeft, float ankleRight)
        {
            Turn(foreLeft, foreLeftRest, elbowLeft);
            Turn(foreRight, foreRightRest, elbowRight);
            Turn(shinLeft, shinLeftRest, kneeLeft);
            Turn(shinRight, shinRightRest, kneeRight);
            Turn(footLeft, footLeftRest, ankleLeft);
            Turn(footRight, footRightRest, ankleRight);
        }

        private void Turn(Transform part, Quaternion rest, float degrees)
        {
            part.localRotation = rest;
            part.rotation = Quaternion.AngleAxis(degrees, transform.right) * part.rotation;
        }
    }
}
