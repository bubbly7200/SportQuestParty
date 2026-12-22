using SportQuestParty.Models;

namespace SportQuestParty.Services.Game
{
    /// <summary>A round disc on the table: 5 red, 5 blue and 1 ball.</summary>
    public class Body
    {
        public double X, Y, Vx, Vy, R, M;
        public Body(double x, double y, double r, double m) { X = x; Y = y; R = r; M = m; }
        public bool IsMoving => Vx != 0 || Vy != 0;
    }

    public class ShotResult
    {
        /// <summary>Positions of all 11 bodies for every physics step: [x0,y0,x1,y1,...]</summary>
        public List<float[]> Frames { get; } = new();
        /// <summary>Team that scored during this shot, or null.</summary>
        public Team? GoalBy { get; set; }
    }

    /// <summary>
    /// Server-side physics for Finger Soccer. The server is the "referee": it runs the whole shot
    /// and sends the recorded frames to every device, so all players see exactly the same thing.
    /// Field is 360 x 560 units. Team A (Red) defends the bottom goal, Team B (Blue) the top goal.
    /// </summary>
    public static class SoccerEngine
    {
        public const double W = 360, H = 560;
        public const double FX0 = 20, FX1 = 340, FY0 = 40, FY1 = 520;   // field lines
        public const double M0 = 135, M1 = 225;                         // goal mouth (x range)
        public const double DiscR = 16, BallR = 10, DiscMass = 2, BallMass = 1;
        public const double MaxPower = 16, MinPower = 0.8;
        public const int BallIndex = 10;
        const double Friction = 0.982, StopSpeed = 0.06, WallBounce = 0.8, Restitution = 0.9;
        const int SubSteps = 3, MaxFrames = 1500;

        static readonly (double x, double y)[] Formation =
            { (180, 495), (105, 430), (255, 430), (180, 440), (180, 360) };

        public static Body[] CreateBodies()
        {
            var list = new List<Body>();
            foreach (var (x, y) in Formation) list.Add(new Body(x, y, DiscR, DiscMass));      // 0-4  Team A
            foreach (var (x, y) in Formation) list.Add(new Body(x, H - y, DiscR, DiscMass));  // 5-9  Team B
            list.Add(new Body(W / 2, H / 2, BallR, BallMass));                                 // 10   ball
            return list.ToArray();
        }

        public static void Reset(Body[] bodies)
        {
            var fresh = CreateBodies();
            for (int i = 0; i < bodies.Length; i++) bodies[i] = fresh[i];
        }

        public static bool DiscBelongsTo(int index, Team team) =>
            team == Team.A ? index is >= 0 and <= 4 : index is >= 5 and <= 9;

        /// <summary>Flick one disc and simulate until everything stops or a goal is scored.</summary>
        public static ShotResult Shoot(Body[] bodies, int discIndex, double vx, double vy)
        {
            var mag = Math.Sqrt(vx * vx + vy * vy);
            if (mag > MaxPower) { vx = vx / mag * MaxPower; vy = vy / mag * MaxPower; }
            bodies[discIndex].Vx = vx;
            bodies[discIndex].Vy = vy;

            var result = new ShotResult();
            for (int f = 0; f < MaxFrames; f++)
            {
                Step(bodies);
                result.Frames.Add(Snapshot(bodies));

                var ball = bodies[BallIndex];
                if (ball.Y < FY0 - ball.R) { result.GoalBy = Team.A; break; }   // into the top goal
                if (ball.Y > FY1 + ball.R) { result.GoalBy = Team.B; break; }   // into the bottom goal
                if (bodies.All(b => !b.IsMoving)) break;
            }
            foreach (var b in bodies) { b.Vx = 0; b.Vy = 0; }
            return result;
        }

        public static float[] Snapshot(Body[] bodies)
        {
            var arr = new float[bodies.Length * 2];
            for (int i = 0; i < bodies.Length; i++)
            {
                arr[i * 2] = (float)Math.Round(bodies[i].X, 1);
                arr[i * 2 + 1] = (float)Math.Round(bodies[i].Y, 1);
            }
            return arr;
        }

        static void Step(Body[] bodies)
        {
            for (int s = 0; s < SubSteps; s++)
            {
                for (int i = 0; i < bodies.Length; i++)
                {
                    var b = bodies[i];
                    b.X += b.Vx / SubSteps;
                    b.Y += b.Vy / SubSteps;
                    Walls(b, i == BallIndex);
                }
                for (int i = 0; i < bodies.Length; i++)
                    for (int k = i + 1; k < bodies.Length; k++)
                        Collide(bodies[i], bodies[k]);
            }
            foreach (var b in bodies)
            {
                b.Vx *= Friction;
                b.Vy *= Friction;
                if (Math.Sqrt(b.Vx * b.Vx + b.Vy * b.Vy) < StopSpeed) { b.Vx = 0; b.Vy = 0; }
            }
        }

        static void Walls(Body b, bool isBall)
        {
            if (b.X - b.R < FX0) { b.X = FX0 + b.R; b.Vx *= -WallBounce; }
            if (b.X + b.R > FX1) { b.X = FX1 - b.R; b.Vx *= -WallBounce; }

            // Only the ball may pass through the goal mouth
            bool inMouth = isBall && b.X > M0 + b.R * 0.3 && b.X < M1 - b.R * 0.3;
            if (b.Y - b.R < FY0 && !inMouth) { b.Y = FY0 + b.R; b.Vy *= -WallBounce; }
            if (b.Y + b.R > FY1 && !inMouth) { b.Y = FY1 - b.R; b.Vy *= -WallBounce; }
            if (inMouth && (b.Y < FY0 || b.Y > FY1))
            {
                // inside the goal: the posts act as side walls
                if (b.X - b.R < M0) { b.X = M0 + b.R; b.Vx *= -WallBounce; }
                if (b.X + b.R > M1) { b.X = M1 - b.R; b.Vx *= -WallBounce; }
            }
        }

        static void Collide(Body a, Body b)
        {
            double dx = b.X - a.X, dy = b.Y - a.Y, d = Math.Sqrt(dx * dx + dy * dy), rr = a.R + b.R;
            if (d == 0 || d >= rr) return;
            double nx = dx / d, ny = dy / d, overlap = rr - d, tm = a.M + b.M;
            a.X -= nx * overlap * b.M / tm; a.Y -= ny * overlap * b.M / tm;
            b.X += nx * overlap * a.M / tm; b.Y += ny * overlap * a.M / tm;
            double rv = (b.Vx - a.Vx) * nx + (b.Vy - a.Vy) * ny;
            if (rv > 0) return;
            double j = -(1 + Restitution) * rv / (1 / a.M + 1 / b.M);
            a.Vx -= j * nx / a.M; a.Vy -= j * ny / a.M;
            b.Vx += j * nx / b.M; b.Vy += j * ny / b.M;
        }
    }
}
