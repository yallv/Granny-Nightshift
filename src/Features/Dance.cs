using Q = UnityEngine.Quaternion;

public sealed partial class Nightshift
{
    static readonly string[] Routines = {
        "Gangnam Style", "Брейк", "Шаффл", "Вертушка", "Робот",
        "Казачок", "Флосс", "Волна", "Канкан", "Диско"
    };
    enum PlayOrder { Cycle, Shuffle, Repeat }
    PlayOrder danceOrder;
    readonly System.Random choreography = new();
    bool discoRunning, danceEnabled, dancePaused, danceFault, playerTab;
    DanceRig dancer;
    float danceRate = 1, danceBeat, lastDanceTime;
    int routine;
    string DanceName => Routines[routine];

    void PickRoutine(int index)
    {
        routine = index;
        danceOrder = PlayOrder.Repeat;
        EnableDance(true);
    }

    void EnableDance(bool enabled)
    {
        danceEnabled = enabled;
        dancePaused = danceFault = false;
        danceBeat = 0;
        lastDanceTime = Now;
        if (!enabled) StopDance();
        dirty = true;
    }

    void NextMove()
    {
        routine = (routine + 1) % Routines.Length;
        EnableDance(true);
        if (!open) Toast(DanceName);
    }

    void DanceTick()
    {
        if (!danceEnabled || !InHouse || !G || !model || !model.gameObject.activeInHierarchy)
        {
            StopDance();
            return;
        }
        if (danceFault) return;
        try
        {
            float now = Now;
            if (dancer == null)
            {
                dancer = new DanceRig(model, granny.transform, gSize);
                if (!On(Opt.Freeze)) PauseAgent(granny, true, 0);
                dancer.Begin();
                lastDanceTime = now;
                dirty = true;
            }
            // Advance from the current phase so rate changes never jump between poses.
            if (!dancePaused) danceBeat += Math.Clamp(now - lastDanceTime, 0, .25f) * 1.7f * danceRate;
            lastDanceTime = now;
            if (danceBeat >= 8)
            {
                danceBeat %= 8;
                if (danceOrder != PlayOrder.Repeat)
                {
                    int step = danceOrder == PlayOrder.Cycle ? 1 : choreography.Next(1, Routines.Length);
                    routine = (routine + step) % Routines.Length;
                    dirty = true;
                }
            }
            dancer.Pose(routine, danceBeat, p.transform.position, gSize, On(Opt.BigHead), On(Opt.Bounce));
            StageTick();
        }
        catch (Exception ex)
        {
            danceFault = true;
            danceEnabled = false;
            StopDance();
            LoggerInstance.Warning("Dance rig: " + ex.Message);
            Toast("Танец недоступен для этой модели");
        }
    }

    void StopDance()
    {
        ReleaseStage();
        if (dancer == null) return;
        var previous = dancer;
        dancer = null;
        dirty = true;
        try { previous.Restore(); }
        finally { if (!On(Opt.Freeze)) PauseAgent(granny, false, 0); }
    }

    void ResetDances()
    {
        discoRunning = playerTab = false;
        danceRate = 1;
        danceOrder = PlayOrder.Cycle;
        routine = 0;
        EnableDance(false);
    }

    // Only the visual skeleton moves. The navigation root stays on its current polygon.
    sealed class DanceRig
    {
        readonly Transform root, hips, chest, neck, head, crown;
        readonly Animation animation;
        readonly MeshRenderer prop;
        readonly bool animated, visible;
        readonly Q restBasis;
        readonly float units;
        readonly V headScale;
        readonly List<Joint> joints = new();
        readonly Limb[] arms = new Limb[2], legs = new Limb[2];
        readonly Transform[] toes = new Transform[2], fingers = new Transform[2];
        Q facing;

        readonly struct Joint
        {
            readonly Transform bone;
            readonly V point;
            readonly Q rotation;
            public Joint(Transform t)
            {
                bone = t; point = t.localPosition; rotation = t.localRotation;
            }
            public void Reset()
            {
                if (!bone) return;
                bone.localRotation = rotation;
                bone.localPosition = point;
            }
        }

        // Two-link inverse kinematics. The pole chooses the elbow or knee side.
        readonly struct Limb
        {
            public readonly Transform upper, lower, end;
            public float Length => V.Distance(upper.position, lower.position) + V.Distance(lower.position, end.position);
            public Limb(Transform a, Transform b, Transform c)
            {
                upper = a; lower = b; end = c;
            }
            public void Reach(V goal, V pole)
            {
                V origin = upper.position;
                float a = V.Distance(lower.position, origin);
                float b = V.Distance(end.position, lower.position);
                V delta = goal - origin;
                float length = delta.magnitude;
                if (length < .0001f || a < .0001f || b < .0001f) return;
                V axis = delta / length;
                float d = Math.Clamp(length, Math.Abs(a - b) + .00001f, a + b - .00001f);
                float x = (a * a - b * b + d * d) / (2 * d);
                V side = pole - axis * V.Dot(pole, axis);
                if (side.sqrMagnitude < .0001f) side = V.Cross(axis, V.right);
                V mid = origin + axis * x + side.normalized * MathF.Sqrt(Math.Max(0, a * a - x * x));
                Aim(upper, lower, mid - origin);
                Aim(lower, end, origin + axis * d - lower.position);
            }
        }

        static void Aim(Transform start, Transform tip, V direction)
        {
            if (direction.sqrMagnitude > .000001f)
                start.rotation = Q.FromToRotation(tip.position - start.position, direction) * start.rotation;
        }

        public DanceRig(Transform model, Transform agent, float size)
        {
            root = agent;
            var bones = model.GetComponentsInChildren<Transform>(true);
            Transform Find(string name) => bones.FirstOrDefault(b => b && b.name == name);
            Transform Bind(string name)
            {
                Transform bone = Find("Bip01 " + name);
                if (!bone) throw new InvalidOperationException("Missing joint " + name);
                joints.Add(new Joint(bone));
                return bone;
            }

            animation = model.GetComponent<Animation>();
            animated = animation && animation.enabled;
            var bat = Find("BatBloody");
            prop = bat ? bat.GetComponent<MeshRenderer>() : null;
            visible = prop && prop.enabled;
            hips = Bind("Pelvis");
            chest = Bind("Spine1");
            neck = Bind("Neck");
            head = Bind("Head");
            headScale = head.localScale;
            crown = Bind("HeadNub");
            for (int i = 0; i < 2; i++)
            {
                string side = i == 0 ? "L " : "R ";
                arms[i] = new Limb(Bind(side + "UpperArm"), Bind(side + "Forearm"), Bind(side + "Hand"));
                legs[i] = new Limb(Bind(side + "Thigh"), Bind(side + "Calf"), Bind(side + "Foot"));
                toes[i] = Bind(side + "Toe0");
                fingers[i] = Find("SlendrinaMom " + side + "Finger2");
            }
            V up = (neck.position - hips.position).normalized;
            V lateral = legs[1].upper.position - legs[0].upper.position;
            Q basis = Q.LookRotation(V.Cross(lateral, up), up);
            restBasis = Q.Inverse(basis) * hips.rotation;
            facing = Q.LookRotation(V.ProjectOnPlane(root.forward, V.up), V.up);
            units = (legs[0].Length + legs[1].Length) / (4.24f * size);
            if (!float.IsFinite(units) || units < .01f) throw new InvalidOperationException("Invalid leg length");
        }

        public void Begin()
        {
            if (animated && animation) animation.enabled = false;
            if (visible && prop) prop.enabled = false;
        }

        public void Restore()
        {
            foreach (var j in joints) j.Reset();
            if (head) head.localScale = headScale;
            if (visible && prop) prop.enabled = true;
            if (animated && animation) animation.enabled = true;
        }

        static float Ease(float a, float b, float t)
        {
            float x = Math.Clamp((t - a) / (b - a), 0f, 1f);
            return x * x * (3 - 2 * x);
        }

        static float Wave(float beats) => MathF.Sin(2 * MathF.PI * beats);
        static float Cos(float beats) => MathF.Cos(2 * MathF.PI * beats);

        static float Lock(float t) => Math.Clamp(Wave(t * .5f) * 3.4f, -1, 1);

        public void Pose(int move, float t, V spectator, float size, bool bigHead, bool trampoline)
        {
            // Derive every frame from the captured pose so rotations cannot accumulate.
            foreach (var j in joints) j.Reset();
            head.localScale = headScale * (bigHead ? 1.82f : 1);
            V toward = V.ProjectOnPlane(spectator - root.position, V.up);
            if (toward.sqrMagnitude > .04f)
                facing = Q.RotateTowards(facing, Q.LookRotation(toward, V.up), 140 * Time.unscaledDeltaTime);

            float u = units * size;
            float weight = Ease(0, .55f, t) * (1 - Ease(7.45f, 8, t));
            float swing = Wave(t * .5f), bounce = .5f - .5f * Cos(t);
            float x = 0, y = 2.26f, z = 0, yaw = 0, pitch = 0, roll = 0, twist = 0;
            float floor = 0, spin = 0, jump = 0;
            switch (move)
            {
                case 0: // Crossed reins, alternating knee lifts, then an overhead lasso.
                    x = .22f * swing;
                    y = 1.90f + .38f * bounce;
                    pitch = 9 - 5 * bounce;
                    roll = -7 * swing;
                    twist = 10 * Cos(t * .5f);
                    break;
                case 1: // Drop to the shoulders and sweep both legs through a windmill.
                    floor = Ease(.5f, 2, t) * (1 - Ease(6.5f, 7.7f, t));
                    spin = Ease(.75f, 7.25f, t);
                    yaw = 360 * 4 * spin;
                    pitch = -floor * (111 + 7 * Wave(t));
                    roll = 12 * floor * swing;
                    y = 2.26f - .86f * floor - .52f * MathF.Sin(floor * MathF.PI);
                    z = .44f * floor;
                    break;
                case 2: // Shuffle with opposing arms and a heel slide.
                    x = .32f * swing;
                    y = 2.04f + .17f * bounce;
                    pitch = 9;
                    yaw = -18 * swing;
                    twist = 24 * swing;
                    roll = -8 * swing;
                    break;
                case 3: // Turn on one foot, switch support, then land.
                    spin = Ease(.5f, 3.45f, t) - Ease(4.5f, 7.45f, t);
                    yaw = 720 * spin;
                    jump = .36f * Math.Max(0, 1 - MathF.Pow((t - 4) / .34f, 2));
                    y = 2.31f + jump - .20f * Cos(t);
                    roll = 8 * swing;
                    break;
                case 4: // Robot: lock the chest on alternating half-beats.
                    float snap = Lock(t);
                    yaw = 28 * snap;
                    roll = 10 * Lock(t + .5f);
                    x = -.16f * snap;
                    y = 2.07f + .11f * Lock(2 * t);
                    twist = -18 * Lock(t + .25f);
                    break;
                case 5: // Squat and kick on alternate beats.
                    y = 1.11f + .28f * bounce;
                    pitch = -10;
                    roll = -9 * swing;
                    x = .38f * swing;
                    break;
                case 6: // Floss: counter-swing the hips and shoulders.
                    x = -.43f * swing;
                    roll = -12 * swing;
                    twist = 18 * Cos(t * .5f);
                    y = 2.06f + .13f * bounce;
                    break;
                case 7: // Wave from one wrist, across the shoulders, to the other.
                    roll = 17 * Wave(t * .25f);
                    twist = 19 * Cos(t * .25f);
                    pitch = 8 * Wave(t * .5f);
                    y = 2.12f + .12f * Cos(t * .5f);
                    x = .30f * Wave(t * .25f);
                    break;
                case 8: // Can-can: supporting heel rises before the high kick.
                    x = .28f * swing;
                    jump = .18f * Math.Max(0, Cos(t));
                    y = 2.12f + jump;
                    pitch = -14 * bounce;
                    roll = -7 * swing;
                    break;
                case 9: // Alternating diagonal points and side steps.
                    x = .40f * swing;
                    y = 1.96f + .26f * bounce;
                    twist = -23 * swing;
                    roll = 15 * swing;
                    break;
            }

            // A completed windmill is four full turns. Fading its unwrapped
            // angle to zero would rewind the entire spin during the landing.
            var turn = facing * Q.Euler(0, move == 1 ? yaw : yaw * weight, 0);
            Q torso = turn * Q.Euler(pitch * weight, 0, roll * weight);
            V origin = root.position;
            hips.position = origin + turn * new V(x * weight, 2.26f + (y - 2.26f) * weight, z * weight) * u;
            hips.rotation = torso * restBasis;
            chest.rotation = Q.AngleAxis(twist * weight, torso * V.up) * chest.rotation;
            Aim(head, crown, torso * Q.Euler(weight * (6 * Cos(t) + floor * 29), 0, -6 * swing * weight) * V.up);

            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1 : 1;
                float high = Math.Max(0, -s * swing);
                V restHand = new V(.87f * s, -.05f, .43f);
                V restFoot = new V(.41f * s, .30f, .02f);
                V hand = restHand, foot = restFoot;
                V elbow = new V(s, -.45f, -.55f);
                V knee = new V(s * .32f, 0, 1);
                V toe = new V(.1f * s, -.30f, 1);
                switch (move)
                {
                    case 0:
                        foot = new V(s * (.60f + .36f * high), .30f + .57f * high, .36f * high);
                        hand = new V(-s * .19f, .98f + .18f * Cos(t) + s * .13f, .96f);
                        elbow = new V(s, -.22f, .12f);
                        knee.x = .86f * s;
                        if (i == 1)
                        {
                            float lift = Ease(3.35f, 4.12f, t) * (1 - Ease(7.22f, 7.9f, t));
                            hand = V.Lerp(hand, new V(.69f + .49f * Cos(t), 2.65f + .09f * swing, .43f * Wave(t)), lift);
                            elbow = V.Lerp(elbow, new V(1, .2f, -.48f), lift);
                        }
                        break;
                    case 1:
                        float scissor = s * Wave(t);
                        V air = new V(s * 1.46f, .62f + .67f * scissor, 1.37f - .38f * scissor);
                        foot = V.Lerp(new V(.68f * s, .30f, .65f), new V(0, y, z) + air, Ease(.42f, 1, floor));
                        hand = V.Lerp(new V(1.05f * s, -.32f, .60f),
                            new V(1.40f * s, -y + .19f + .21f * Math.Max(0, scissor), -1.02f), Ease(.06f, .60f, floor));
                        knee = V.Lerp(knee, new V(s * .15f, 1, .32f), floor);
                        elbow = V.Lerp(elbow, new V(s, .55f, -.40f), floor);
                        toe = V.Lerp(toe, air, Ease(.42f, 1, floor));
                        break;
                    case 2:
                        foot = new V(s * (.38f + .19f * Cos(t)), .30f + .70f * high, s * .77f * Cos(.5f * t));
                        hand = new V(s * .84f, .31f + .74f * high, .34f + s * .80f * Cos(.5f * t));
                        toe.x = s * .54f * Wave(t);
                        break;
                    case 3:
                        float reach = .5f - .5f * Cos(t * .5f);
                        float raise = Math.Max(0, (i == 0 ? 1 : -1) * (float)Math.Tanh(4 * (t - 4)));
                        float tuck = raise * (1 - Ease(3.1f, 3.85f, t) + Ease(4.15f, 4.9f, t));
                        foot = new V(s * (.16f + .46f * tuck), .30f + jump + 1.05f * tuck, -.77f * tuck);
                        hand = new V(s * (2.03f - 1.4f * reach), 1.35f + 1.42f * reach, .18f);
                        elbow = new V(s, -.3f, -.6f);
                        break;
                    case 4:
                        float lockArm = s * Lock(t);
                        hand = new V(s * (1.30f + .27f * Lock(t + .5f)), 1.14f + .92f * lockArm, .62f);
                        elbow = new V(s, -lockArm, -.85f);
                        foot = new V(.58f * s, .30f + .32f * high, .36f * lockArm);
                        break;
                    case 5:
                        foot = new V(s * (.49f + .19f * high), .31f + .72f * high, .22f + 1.94f * high);
                        hand = new V(-s * .58f, 1.04f + .13f * s, .64f);
                        elbow = new V(s, -.05f, .22f);
                        knee = new V(s * .75f, .83f, .95f);
                        toe = new V(.14f * s, -.26f + 1.12f * high, 1);
                        break;
                    case 6:
                        float cross = Wave(t * .5f + .035f);
                        float behind = Ease(.0f, .48f, -s * cross) * Ease(-.28f, .28f, Cos(t * .25f + .1f));
                        hand = new V(.74f * s + 1.22f * cross, .09f + .28f * Math.Abs(cross), .69f - 1.46f * behind);
                        elbow = new V(s, -.33f, -.34f);
                        foot = new V(.68f * s, .30f, .08f);
                        break;
                    case 7:
                        float ripple = Wave(t * .25f - s * .27f);
                        hand = new V(s * (1.87f - .26f * Math.Abs(ripple)), 1.42f + .99f * ripple, .48f);
                        elbow = new V(s, Wave(t * .25f - s * .12f), -.50f);
                        foot = new V(.72f * s, .30f, .19f * s);
                        break;
                    case 8:
                        float kick = high * high;
                        foot = new V(s * (.32f + .41f * high), .30f + jump + 2.63f * kick, 1.67f * high);
                        knee = new V(.19f * s, 1, .53f);
                        toe = new V(.10f * s, -.26f + 1.24f * kick, 1);
                        hand = new V(1.62f * s, 1.02f + .51f * bounce, .37f);
                        break;
                    case 9:
                        float point = .5f + .5f * swing * s;
                        hand = V.Lerp(new V(.48f * s, .19f, .46f), new V(1.46f * s, 2.64f, .36f), point);
                        elbow = new V(s, -.16f, -.86f);
                        foot = new V(s * (.56f + .27f * point), .30f + .22f * high, .28f * high);
                        break;
                }
                V wrist = hips.position + turn * V.Lerp(restHand, hand, weight) * u;
                V ankle = origin + turn * V.Lerp(restFoot, foot, weight) * u;
                arms[i].Reach(wrist, turn * elbow);
                if (fingers[i] && floor > .01f)
                {
                    var palm = arms[i].end;
                    V axis = fingers[i].position - palm.position;
                    Q align = Q.FromToRotation(axis, turn * new V(.72f * s, -.26f, -.55f));
                    palm.rotation = Q.Slerp(Q.identity, align, Ease(.10f, .57f, floor)) * palm.rotation;
                }
                legs[i].Reach(ankle, turn * knee);
                Aim(legs[i].end, toes[i], turn * toe);
            }

            // Keep the head, feet and wrists above the deck at all supported scales.
            float low = Math.Min(crown.position.y, head.position.y - (bigHead ? .60f : .30f) * u);
            for (int i = 0; i < 2; i++)
            {
                low = Math.Min(low, arms[i].end.position.y - .14f * u);
                low = Math.Min(low, Math.Min(toes[i].position.y, legs[i].end.position.y - .18f * u));
            }
            if (low < origin.y) hips.position += V.up * (origin.y - low);
            if (trampoline)
            {
                float phase = t % 1;
                hips.position += V.up * (4 * phase * (1 - phase) * .93f * u);
            }
        }
    }
}
