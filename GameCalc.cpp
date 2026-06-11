// GameCalc.cpp
#include "GameCalc.h"
#include <cmath>
#include <string>
#include <algorithm>

#ifndef M_PI
#define M_PI 3.14159265358979323846
#endif

namespace GameCalc {

    int Terrain(int terrain_raw_value) {
        if (terrain_raw_value < 0) return 100;
        int percentage = 100 - terrain_raw_value;
        if (percentage < 0) percentage = 0;
        return percentage;
    }

    // Réplica do getSlopeBreak (projeção * 1/0.00875), com arredondos de ÂNGULOS (não do resultado)
    double BallBreak(double sinVal, double cosVal, double ballX, double ballZ) {
        const double PIXEL_CONST = 1.0 / 0.00875;

        if (sinVal == 0.0 || cosVal == 0.0 || ballX == 0.0 || ballZ == 0.0) {
            return 0.0;
        }

        sinVal = std::clamp(sinVal, -1.0, 1.0);
        cosVal = std::clamp(cosVal, -1.0, 1.0);

        auto rad2deg = [](double r) { return r * 180.0 / M_PI; };

        double graus_sin = std::round(rad2deg(std::asin(sinVal)) * 100.0) / 100.0;
        double graus_cos = std::round(rad2deg(std::acos(cosVal)) * 100.0) / 100.0;

        if (!std::isfinite(graus_sin)) graus_sin = 0.0;
        if (!std::isfinite(graus_cos)) graus_cos = 0.0;

        double mira = (graus_sin < 0.0) ? 180.0 - (graus_cos - 180.0) : graus_cos;

        double mira_radiano = -mira * M_PI / 180.0;
        double c = std::cos(mira_radiano);
        double s_neg = -std::sin(mira_radiano);

        double result = ((ballX * c) + (ballZ * s_neg)) * -1.0 * PIXEL_CONST;

        if (result == -0.0) result = 0.0;
        return result;
    }

    double PB(double x1, double x2, double z1, double z2, double charGridMem) {
        double cameraAngle = atan2(x2 - x1, z2 - z1);
        double distanceRoot = sqrt(pow(x2 - x1, 2) + pow(z2 - z1, 2));
        double radsex = charGridMem;
        double rad = fmod(fabs(radsex), 6.28318530717659);
        rad *= (radsex <= 0 ? -1 : 1);
        double pb2 = ((distanceRoot * 0.3125) * tan(rad + cameraAngle)) / (1.5 * 0.2167) * -1;
        return round(pb2 * 100.0) / 100.0;
    }

    // Mantido para compat: seu viewer pode usar
    double DegreeAngle(double x, double y) {
        double angleInRadians = std::atan2(-y, x);
        double angleInDegrees = angleInRadians * (180.0 / M_PI);
        if (angleInDegrees < 0) angleInDegrees += 360.0;
        return angleInDegrees;
    }

    double Angle90(double x, double y) {
        if (x < 0) x = -x;
        if (y < 0) y = -y;
        double angleInRadians = std::atan2(y, x);
        double angleInDegrees = angleInRadians * (180.0 / M_PI);
        if (angleInDegrees < 0) angleInDegrees += 360.0;
        angleInDegrees = std::fmod(angleInDegrees + 90.0, 90.0);
        return angleInDegrees;
    }

    double Distance(double p1, double t1, double p3, double t3) {
        double delta_coord1 = p1 - t1;
        double delta_coord2 = p3 - t3;
        return std::round(std::sqrt(delta_coord1 * delta_coord1 + delta_coord2 * delta_coord2) * 0.312495 * 100.0) / 100.0;
    }

    double Height(double t2, double p2) {
        return std::round((p2 - t2 + 0.14) * (0.312495 * 0.914) * 10.0) / 10.0;
    }

    std::string Spin(double spinMem, double spinMaxMem) {
        char buffer[64];
        sprintf_s(buffer, sizeof(buffer), "%.2f/%g", spinMem, spinMaxMem);
        return std::string(buffer);
    }

    std::string Curve(double curveMem, double curveMaxMem) {
        char buffer[64];
        sprintf_s(buffer, sizeof(buffer), "%.2f/%g", curveMem, curveMaxMem);
        return std::string(buffer);
    }
}
