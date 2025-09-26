/*using UnityEngine;

public class Wheel : WheelBase
{
    public Rigidbody vehicleBody;
    public WheelData wheelDataDTO;
    public TireData tireDataDTO;

    
    [HideInInspector] public RuntimeTireData tireData;

    private Suspension suspension;

    float deltaTime;
    float driveTorque;
    
    

    Vector3 longitudinalDir;
    Vector3 lateralDir;
    Vector3 angularVelocityLocal;

    [HideInInspector] public Vector3 fX, fY;
    [HideInInspector] public float Fx, Fy, Mz;
    [HideInInspector] public float slipRatio, slipAngle, slipPercentage, sideSlip, Fz, camber;

    const float RR_RAD2DEG = Mathf.Rad2Deg;
    const float D3_EPSILON = 1e-6f;
    private void Start()
    {
        suspension = GetComponent<Suspension>();

        tireData = tireDataDTO.data;
        wheelData = wheelDataDTO.data;
    }

    public override void UpdatePhysicsPre(float argDeltaTime)
    {
        deltaTime = argDeltaTime;
        

        if (suspension.IsWheelOnGround)
            GetWheelMotionOnGround(suspension.hit);
        else
            ResetValues();
    }

    public override void UpdatePhysicsDrivetrain(float argDeltaTime, float argDriveTorque, float argBrakeTorque)
    {
        deltaTime = argDeltaTime;
        driveTorque = argDriveTorque;

        if (suspension.IsWheelOnGround)
        {
            CalculateSlip();

            slipPercentage = slipRatio * 100f;
            sideSlip = slipAngle;
            Fz = suspension.fZ.magnitude / 1000f; // N -> kN

            CalcMF52();

            fX = longitudinalDir * Fx;
            fY = lateralDir * Fy;

            float frictionTorque = Fx * wheelData.wheelRadius;
            float brakeSign = (Mathf.Abs(wheelAngularVelocity) > 0.1f)
                ? Mathf.Sign(wheelAngularVelocity)
                : Mathf.Sign(driveTorque - frictionTorque);

            float netTorque = driveTorque - frictionTorque - argBrakeTorque * brakeSign;
            float wheelAngularAcceleration = netTorque / wheelData.wheelInertia;
            wheelAngularVelocity += wheelAngularAcceleration * deltaTime;

            if (Mathf.Abs(wheelAngularVelocity) < 0.05f && argBrakeTorque > Mathf.Abs(driveTorque - frictionTorque))
                wheelAngularVelocity = 0f;
        }
        else
        {
            float brakeSign = (Mathf.Abs(wheelAngularVelocity) > 0.1f) ? Mathf.Sign(wheelAngularVelocity) : 1f;
            float netTorque = driveTorque - argBrakeTorque * brakeSign;
            float wheelAngularAcceleration = netTorque / wheelData.wheelInertia;
            wheelAngularVelocity += wheelAngularAcceleration * deltaTime;
        }
    }

    public override void UpdatePhysicsPost()
    {
        if (suspension.IsWheelOnGround)
            vehicleBody.AddForceAtPosition(fX + fY, suspension.hit.point);
    }

    void GetWheelMotionOnGround(RaycastHit hit)
    {
        Vector3 vPatch = vehicleBody.GetPointVelocity(hit.point);
        Vector3 n = hit.normal;
        Vector3 fwdGuess = transform.forward;
        Vector3 longT = Vector3.Normalize(Vector3.Cross(n, Vector3.Cross(fwdGuess, n)));
        Vector3 latT = Vector3.Normalize(Vector3.Cross(n, longT));

        longitudinalDir = longT;
        lateralDir = latT;

        linearVelocityLocal = new Vector3(Vector3.Dot(vPatch, latT), 0f, Vector3.Dot(vPatch, longT));
        angularVelocityLocal = linearVelocityLocal / wheelData.wheelRadius;
    }

    void CalculateSlip()
    {
        float wheelGroundSpeed = linearVelocityLocal.z;
        float wheelSurfaceSpeed = wheelAngularVelocity * wheelData.wheelRadius;

        float denom = Mathf.Max(0.1f, Mathf.Abs(wheelGroundSpeed));
        slipRatio = (wheelSurfaceSpeed - wheelGroundSpeed) / denom;

        if (Mathf.Abs(linearVelocityLocal.z) > 0.1f)
            slipAngle = Mathf.Atan2(-linearVelocityLocal.x, linearVelocityLocal.z) * RR_RAD2DEG;
        else
            slipAngle = 0f;
    }

    void ResetValues()
    {
        slipAngle = slipRatio = 0f;
        fX = fY = Vector3.zero;
    }

    void CalcMF52()
    {
        float Fx0, Dx, Cx, Ex, Bx, dfz, Fz0, Fz0_der;
        float kx, k, mux, sign_kx;
        float Shx, Svx, Kx, gamma, gamma_x;
        float Fzn;
        float tmp;

      
        k = slipPercentage * 0.01f;   
        Fzn = Fz * 1000.0f;         
        Fz0 = tireData.fz0;
        Fz0_der = tireData.lfz0 * Fz0;
        dfz = (Fzn - Fz0_der) / Fz0_der;
        gamma = camber / RR_RAD2DEG;


        Shx = (tireData.phx1 + tireData.phx2 * dfz) * tireData.lhx;
        Svx = Fzn * (tireData.pvx1 + tireData.pvx2 * dfz) * tireData.lvx * tireData.lmux;
        kx = k + Shx;
        sign_kx = kx < 0 ? -1.0f : 1.0f;

        gamma_x = gamma * tireData.lgax;

        Cx = tireData.pcx1 * tireData.lcx;
        mux = (tireData.pdx1 + tireData.pdx2 * dfz) * (1.0f - tireData.pdx3 * gamma_x * gamma_x) * tireData.lmux;
        Ex = (tireData.pex1 + tireData.pex2 * dfz + tireData.pex3 * dfz * dfz) * (1.0f - tireData.pex4 * sign_kx) * tireData.lex;
        if (Ex > 1.0f) Ex = 1.0f;
        Dx = mux * Fzn;
        Kx = Fzn * (tireData.pkx1 + tireData.pkx2 * dfz) * Mathf.Exp(tireData.pkx3 * dfz) * tireData.lkx;

        tmp = Cx * Dx;
        if (Mathf.Abs(tmp) < 0.001f) Bx = Kx / (tmp + 0.001f);
        else Bx = Kx / tmp;

        tmp = Bx * kx;
        Fx0 = Dx * Mathf.Sin(Cx * Mathf.Atan(tmp - Ex * (tmp - Mathf.Atan(tmp)))) + Svx;


        float Fy0, Dy, Cy, Ey, By;
        float localMuy;
        float Shy, Svy, Ky;
        float say, sign_alpha_y;
        float gamma_y;
        float alpha;

        alpha = sideSlip / RR_RAD2DEG;
        gamma_y = gamma * tireData.lgay;

        Cy = tireData.pcy1 * tireData.lcy;
        localMuy = (tireData.pdy1 + tireData.pdy2 * dfz) * (1.0f - tireData.pdy3 * gamma_y * gamma_y) * tireData.lmuy;
        Dy = localMuy * Fzn;
        Ky = tireData.pky1 * Fz0_der * Mathf.Sin(2.0f * Mathf.Atan(Fzn / (tireData.pky2 * Fz0_der))) * (1.0f - tireData.pky3 * Mathf.Abs(gamma_y)) * tireData.lfz0 * tireData.lky;

        tmp = Cy * Dy;
        if (Mathf.Abs(tmp) < 0.001f) By = Ky / (tmp + 0.001f);
        else By = Ky / tmp;

        Shy = (tireData.phy1 + tireData.phy2 * dfz) * tireData.lhy + tireData.phy3 * gamma_y;
        Svy = Fzn * ((tireData.pvy1 + tireData.pvy2 * dfz) * tireData.lvy + (tireData.pvy3 + tireData.pvy4 * dfz) * gamma_y) * tireData.lmuy;
        say = alpha + Shy;

        sign_alpha_y = say < 0 ? -1.0f : 1.0f;
        Ey = (tireData.pey1 + tireData.pey2 * dfz) * (1.0f - (tireData.pey3 + tireData.pey4 * gamma_y) * sign_alpha_y) * tireData.ley;
        if (Ey > 1.0f) Ey = 1.0f;

        tmp = By * say;
        Fy0 = Dy * Mathf.Sin(Cy * Mathf.Atan(tmp - Ey * (tmp - Mathf.Atan(tmp)))) + Svy;


        float Mzr;
        float t0, Dt, Ct, Bt, alpha_t, Et, gamma_z;
        float Sht, Shf;
        float Br, R0;
        float alpha_r, Dr;
        const float lr = 1.0f;

        R0 = tireData.r0;
        gamma_z = gamma * tireData.lgaz;

        Sht = tireData.qhz1 + tireData.qhz2 * dfz + (tireData.qhz3 + tireData.qhz4 * dfz) * gamma_z;
        alpha_t = alpha + Sht;

        if (Mathf.Abs(Ky) < 0.001f) Ky = Ky < 0 ? -0.001f : 0.001f;

        Shf = Shy + Svy / Ky;
        alpha_r = alpha + Shf;
        Bt = (tireData.qbz1 + tireData.qbz2 * dfz + tireData.qbz3 * dfz * dfz) * (1.0f + tireData.qbz4 * gamma_z + tireData.qbz5 * Mathf.Abs(gamma_y)) * tireData.lky / tireData.lmuy;
        Ct = tireData.qcz1;
        Dt = Fzn * (tireData.qdz1 + tireData.qdz2 * dfz) * (1.0f + tireData.qdz3 * gamma_z + tireData.qdz4 * gamma_z * gamma_z) * (R0 / Fz0_der) * tireData.lt;

        Et = (tireData.qez1 + tireData.qez2 * dfz + tireData.qez3 * dfz * dfz) * (1.0f + (tireData.qez4 + tireData.qez5 * gamma_z) * (2.0f / Mathf.PI) * Mathf.Atan(Bt * Ct * alpha_t));
        if (Et > 1.0f) Et = 1.0f;

        Br = tireData.qbz9 * tireData.lky / tireData.lmuy + tireData.qbz10 * By * Cy;
        tmp = Bt * alpha_t;
        t0 = Dt * Mathf.Cos(Ct * Mathf.Atan(tmp - Et * (tmp - Mathf.Atan(tmp)))) * Mathf.Cos(alpha);
        Dr = Fzn * ((tireData.qdz6 + tireData.qdz7 * dfz) * lr + (tireData.qdz8 + tireData.qdz9 * dfz) * gamma_z) * R0 * tireData.lmuy;
        Mzr = Dr * Mathf.Cos(Ct * Mathf.Atan(Br * alpha_r)) * Mathf.Cos(alpha);

        Mz = -t0 * Fy0 + Mzr;


        float Shxa, Exa, Cxa, Bxa, alpha_s, Gxa0, Gxa;
        Shxa = tireData.rhx1;
        Exa = tireData.rex1 + tireData.rex2 * dfz;
        Cxa = tireData.rcx1;
        Bxa = tireData.rbx1 * Mathf.Cos(Mathf.Atan(tireData.rbx2 * k)) * tireData.lxal;
        alpha_s = alpha + Shxa;
        Gxa0 = Mathf.Cos(Cxa * Mathf.Atan(Bxa * Shxa - Exa * (Bxa * Shxa - Mathf.Atan(Bxa * Shxa))));
        if (Mathf.Abs(Gxa0) > D3_EPSILON)
            Gxa = Mathf.Cos(Cxa * Mathf.Atan(Bxa * alpha_s - Exa * (Bxa * alpha_s - Mathf.Atan(Bxa * alpha_s)))) / Gxa0;
        else
            Gxa = 0f;
        Fx = Gxa * Fx0;


        float Dvyk, Svyk, Shyk, Eyk, Cyk, Byk, ks, Gyk0, Gyk;
        Dvyk = tireData.muy * Fz * (tireData.rvy1 + tireData.rvy2 * dfz + tireData.rvy3 * gamma) * Mathf.Cos(Mathf.Atan(tireData.rvy4 * alpha));
        Svyk = Dvyk * Mathf.Sin(tireData.rvy5 * Mathf.Atan(tireData.rvy6 * k)) * tireData.lvyka;
        Shyk = tireData.rhy1 + tireData.rhy2 * dfz;
        Eyk = tireData.rey1 + tireData.rey2 * dfz;
        Cyk = tireData.rcy1;
        Byk = tireData.rby1 * Mathf.Cos(Mathf.Atan(tireData.rby2 * (alpha - tireData.rby3))) * tireData.lyka;
        ks = k + Shyk;
        Gyk0 = Mathf.Cos(Cyk * Mathf.Atan(Byk * Shyk - Eyk * (Byk * Shyk - Mathf.Atan(Byk * Shyk))));
        Gyk = Mathf.Cos(Cyk * Mathf.Atan(Byk * ks - Eyk * (Byk * ks - Mathf.Atan(Byk * ks)))) / Gyk0;

        Fy = Gyk * Fy0 + Svyk;


        float alpha_r_eq, alpha_t_eq, Fy_der;
        float sign_alpha_t, sign_alpha_r;
        float kk, s, t;

        sign_alpha_t = alpha_t >= 0 ? 1.0f : -1.0f;
        sign_alpha_r = alpha_r >= 0 ? 1.0f : -1.0f;
        kk = Kx / Ky;
        kk = (kk * kk * k * k);
        alpha_r_eq = Mathf.Sqrt(alpha_r * alpha_r + kk) * sign_alpha_r;
        alpha_t_eq = Mathf.Sqrt(alpha_t * alpha_t + kk) * sign_alpha_t;
        s = (tireData.ssz1 + tireData.ssz2 * (Fy / Fz0_der) + (tireData.ssz3 + tireData.ssz4 * dfz) * gamma) * R0 * tireData.ls;
        Mzr = Dr * Mathf.Cos(Mathf.Atan(Br * alpha_r_eq)) * Mathf.Cos(alpha);
        Fy_der = Fy - Svyk;
        tmp = Bt * alpha_t_eq;
        t = Dt * Mathf.Cos(Ct * Mathf.Atan(tmp - Et * (tmp - Mathf.Atan(tmp)))) * Mathf.Cos(alpha);

        Mz = -t * Fy_der + Mzr + s * Fx;

  
        Fy = -Fy;
        Mz = -Mz;
    }

    public override RuntimeTireData GetTireData()
    {
        return tireData;
    }
}
*/