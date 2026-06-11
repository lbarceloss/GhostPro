// GameData.cpp
#include "GameData.h"
#include <windows.h>
#include <vector>
#include <string>
#include <cmath>
#include <algorithm>
#define M_PI 3.14159265358979323846;

// Helpers de leitura simples usando sua ReadPointerChain
namespace {
    template<typename T>
    bool ReadAbs(uintptr_t addr, T& out) {
        std::vector<uintptr_t> no;
        return ReadPointerChain<T>(0, addr, no, out, nullptr, false);
    }

    template<typename T>
    bool ReadAbsOff(uintptr_t base, uintptr_t off, T& out) {
        return ReadAbs<T>(base + off, out);
    }

    // Lê ponteiro (u32/u64 conforme build) onde o Lua faz readInteger
    bool ReadPtr(uintptr_t addr, uintptr_t& out) {
        // O jogo é 32-bit; ainda assim usamos uintptr_t
        uint32_t tmp = 0;
        if (!ReadAbs<uint32_t>(addr, tmp)) return false;
        out = static_cast<uintptr_t>(tmp);
        return true;
    }

    bool ReadCString(uintptr_t addr, char* buf, size_t sz) {
        return SafeReadStringFromMemory(addr, buf, sz);
    }

    // resolve a lista "Map" do Lua: const_addr -> chain -> varrer por 'name'
    uintptr_t FindMapEntryTH(const char* name) {
        const uintptr_t CONST_ADDR = HexStringToUint("00E73E60"); // TH
        // chain: [0x34, 0x30, 0x10, 0x2C, 0x18]
        uintptr_t mapEntry = 0;
        if (!ReadPtr(CONST_ADDR, mapEntry)) return 0;

        const uintptr_t link[] = { 0x34, 0x30, 0x10, 0x2C, 0x18 };
        for (uintptr_t v : link) {
            uintptr_t next = 0;
            if (!ReadPtr(mapEntry + v, next)) return 0;
            mapEntry = next;
        }

        // Percorre a lista de entradas, procurando por 'name'
        while (mapEntry) {
            uintptr_t namePtr = 0;
            if (!ReadPtr(mapEntry + 0x04, namePtr)) break;

            char buf[32] = { 0 };
            if (namePtr && ReadCString(namePtr, buf, sizeof(buf))) {
                if (std::string(buf) == std::string(name)) {
                    uintptr_t allocated = 0;
                    if (ReadPtr(mapEntry, allocated)) {
                        return allocated; // ponteiro para o objeto daquele "Map"
                    }
                    break;
                }
            }

            uintptr_t next = 0;
            if (!ReadPtr(mapEntry + 0x14, next)) break;
            mapEntry = next;
        }

        return 0;
    }

    // decodifica o vento clássico (somente leitura) como no Lua (TH)
    // retorna (ok, speed, direction_deg). Se falhar, ok=false.
    std::tuple<bool, float, float> ReadWindClassicTH() {
        const uintptr_t CONST_ADDR_WIND_PTR = HexStringToUint("00E79064"); // TH

        // first_ptr = **(CONST_ADDR_WIND_PTR)
        uintptr_t first_ptr = 0;
        if (!ReadPtr(CONST_ADDR_WIND_PTR, first_ptr)) return { false, 0.f, 0.f };
        if (!ReadPtr(first_ptr, first_ptr))          return { false, 0.f, 0.f };
        if (!ReadPtr(first_ptr, first_ptr))          return { false, 0.f, 0.f };

        // index = *(+0x0C) + *(+0x10) - 1
        uint32_t idx1 = 0, idx2 = 0;
        if (!ReadAbs<uint32_t>(CONST_ADDR_WIND_PTR + 0x0C, idx1)) return { false,0.f,0.f };
        if (!ReadAbs<uint32_t>(CONST_ADDR_WIND_PTR + 0x10, idx2)) return { false,0.f,0.f };
        int index = static_cast<int>(idx1 + idx2) - 1;

        // max_element = *([first_ptr] + 8)
        uintptr_t bracket = 0;
        if (!ReadPtr(first_ptr, bracket)) return { false,0.f,0.f };

        uint32_t max_element = 0;
        if (!ReadAbs<uint32_t>(bracket + 8, max_element)) return { false,0.f,0.f };
        if (max_element == 0) return { false,0.f,0.f };

        if (index >= static_cast<int>(max_element)) index -= max_element;

        // table_ptr = *([first_ptr] + 4)
        uint32_t table_ptr_u32 = 0;
        if (!ReadAbs<uint32_t>(bracket + 4, table_ptr_u32)) return { false,0.f,0.f };
        uintptr_t table_ptr = table_ptr_u32;

        // st = *(table_ptr + index*4)
        uint32_t st_u32 = 0;
        if (!ReadAbs<uint32_t>(table_ptr + index * 4, st_u32)) return { false,0.f,0.f };
        if (st_u32 == 0) return { false,0.f,0.f };
        uintptr_t st = st_u32;

        // address = *st; address ^= *(st+8); address = ~address & 0xFFFFFFFF
        uint32_t a = 0, b = 0;
        if (!ReadAbs<uint32_t>(st, a)) return { false,0.f,0.f };
        if (!ReadAbs<uint32_t>(st + 8, b)) return { false,0.f,0.f };
        uint32_t address = ~((a ^ b)) & 0xFFFFFFFF;
        if (address == 0) return { false,0.f,0.f };
        uintptr_t wind_addr = address;

        // table_wind_value_ptr
        uint8_t flag170 = 0;
        if (!ReadAbs<uint8_t>(wind_addr + 0x170, flag170)) return { false,0.f,0.f };
        uintptr_t table_wind_value_ptr = wind_addr + (flag170 == 0 ? 0xD8 : 0x114);

        auto read_pair_decoded_float = [&](uintptr_t pair_base)->float {
            uint32_t v1 = 0, v2 = 0;
            ReadAbs<uint32_t>(pair_base, v1);
            ReadAbs<uint32_t>(pair_base + 8, v2);
            uint32_t x = ~(v1 ^ v2) & 0xFFFFFFFF;
            float out;
            std::memcpy(&out, &x, sizeof(out));
            return out;
            };

        float s1 = read_pair_decoded_float(table_wind_value_ptr + 0x00); // speed_1
        float s2 = read_pair_decoded_float(table_wind_value_ptr + 0x10); // speed_2
        float s3 = read_pair_decoded_float(table_wind_value_ptr + 0x20); // speed_3

        float wind_speed = std::sqrt(s1 * s1 + s2 * s2 + s3 * s3);
        if (wind_speed <= 0.0f) return { true, 0.0f, 0.0f };

        // direção: sin vem do speed_1, cos do speed_3
        float sinComp = s1 / wind_speed * -1.0f; // invert como no Lua
        float cosComp = s3 / wind_speed;

        auto rad2deg = [](double r) { return r * 180.0 / M_PI; };
        // Ângulos arredondados como no Lua
        double graus_sin = std::round(rad2deg(std::asin(std::clamp((double)sinComp, -1.0, 1.0))) * 100.0) / 100.0;
        double graus_cos = std::round(rad2deg(std::acos(std::clamp((double)cosComp, -1.0, 1.0))) * 100.0) / 100.0;
        double dir = (graus_sin < 0.0) ? 180.0 - (graus_cos - 180.0) : graus_cos;

        return { true, wind_speed, static_cast<float>(dir) };
    }
}

void GameData::Update() {
    uintptr_t moduleBase = (uintptr_t)GetModuleHandleA(NULL);
    std::vector<uintptr_t> no_offsets;

    // --- TEE & PIN (endereços absolutos TH) ---
    ReadAbs<float>(HexStringToUint("00E47EFC"), tee1);
    ReadAbs<float>(HexStringToUint("00E47F00"), tee2);
    ReadAbs<float>(HexStringToUint("00E47F04"), tee3);

    ReadAbs<float>(HexStringToUint("00EFD154"), pin1);
    ReadAbs<float>(HexStringToUint("00EFD158"), pin2);
    ReadAbs<float>(HexStringToUint("00EFD15C"), pin3);

    // --- Mira sin/cos absolutos (TH): const_addr_mira_sin = 0x00EF9320 ---
    float aimCosAbs = 1.f, aimSinAbs = 0.f;
    ReadAbs<float>(HexStringToUint("00F024A0"), aimCosAbs);         // cos
    ReadAbs<float>(HexStringToUint("00F024A8"), aimSinAbs);         // sin

    // Exporta para seus campos (mantém nomes)
    angleCos = ballCos = aimCosAbs;
    angleSin = ballSin = aimSinAbs;

    // --- SCREEN (corrigido: 2 derefs, como no Lua) ---
    uintptr_t screenEntry = FindMapEntryTH("Screen");
    if (screenEntry) {
        uintptr_t screenBase = 0;                 // B = readInteger(A)
        if (ReadPtr(screenEntry, screenBase) && screenBase) {
            uintptr_t screenThis = 0;             // C = readInteger(B + 0x218)
            if (ReadPtr(screenBase + 0x21C, screenThis) && screenThis) {
                ReadAbs<float>(screenThis + 0x1C, xAxis);      // ball_ground[1] (X)
                ReadAbs<float>(screenThis + 0x24, yAxis);      // ball_ground[2] (Z)
                ReadAbs<int>(screenThis + 0xAC, terrainMem); // ground
            }
        }
    }


    // GRID -> characterGrid (radianos da mira do player)
    uintptr_t gridEntry = FindMapEntryTH("Grid");
    if (gridEntry) {
        uintptr_t gridThis = 0;
        if (ReadPtr(gridEntry, gridThis) && gridThis) {
            ReadAbs<float>(gridThis + 0x6944, characterGrid); // TH/USA
        }
    }

    uintptr_t spinEntry = FindMapEntryTH("Spin");
    if (spinEntry) {
        uintptr_t spinThis = 0;
        if (ReadPtr(spinEntry, spinThis) && spinThis) {
            this->pSpinBase = spinThis;

            ReadAbs<float>(spinThis + 0x1C, spin);
            ReadAbs<float>(spinThis + 0x18, curve);
            ReadAbs<float>(spinThis + 0x24, spinMax);
            ReadAbs<float>(spinThis + 0x20, curveMax);
        }
        else {
            this->pSpinBase = 0;
        }
    }
    else {
        this->pSpinBase = 0;
    }

    /*
    // SPIN -> spin/curva e seus limites
    uintptr_t spinEntry = FindMapEntryTH("Spin");
    if (spinEntry) {
        uintptr_t spinThis = 0;
        if (ReadPtr(spinEntry, spinThis) && spinThis) {
            ReadAbs<float>(spinThis + 0x1C, spin);
            ReadAbs<float>(spinThis + 0x18, curve);
            ReadAbs<float>(spinThis + 0x24, spinMax);
            ReadAbs<float>(spinThis + 0x20, curveMax);
        }
    }
    */
    // --- Vento (numérico, decodificado) para ajuste do ângulo (mira) ---
    // Se falhar, mantém string do seu chain antigo.
    float windSpeed = 0.f, windDir = 0.f;
    bool windOK = false;
    {
        auto tup = ReadWindClassicTH();
        windOK = std::get<0>(tup);
        windSpeed = std::get<1>(tup);
        windDir = std::get<2>(tup);
    }

    // Se você ainda quiser manter a leitura da string pela sua chain antiga, mantemos como fallback.
    if (windOK) {
        // Seu chain anterior da string
        std::vector<uintptr_t> chain = {
            HexStringToUint("8"), HexStringToUint("10"), HexStringToUint("28"),
            HexStringToUint("0"), HexStringToUint("0"), HexStringToUint("220"),
            HexStringToUint("28"), HexStringToUint("0")
        };
        uintptr_t base_offset_chain = HexStringToUint("00B006E8"); //1F07BE88 //00B006E8
        uintptr_t wind_string_start_address = 0;
        char dummy_char;
        if (ReadPointerChain<char>(moduleBase, base_offset_chain, chain, dummy_char, &wind_string_start_address, false)
            && wind_string_start_address != 0) {
            char windBuffer[256];
            if (SafeReadStringFromMemory(wind_string_start_address, windBuffer, sizeof(windBuffer))) {
                wind = windBuffer;
            }
            else {
                wind = "0m";
            }
        }
        else {
            wind = "0m";
        }
    }
    else {
        // Formata parecido com CE (ex.: "3.2m @ 187.5°")
        char buf[64];
        std::snprintf(buf, sizeof(buf), "%.1fm", windSpeed);
        wind = buf;
    }

    // --- Cálculos finais (mantendo seus nomes/campos) ---

    // Distância/Altura como no Lua
    distance = GameCalc::Distance(pin1, tee1, pin3, tee3);
    height = GameCalc::Height(tee2, pin2);

    // Ângulo da mira (Lua: usa sin/cos absolutos -> graus -> ajusta com vento)
    auto rad2deg = [](double r) { return r * 180.0 / M_PI; };
    double graus_sin = std::round(rad2deg(std::asin(std::clamp((double)ballSin, -1.0, 1.0))) * 100.0) / 100.0;
    double graus_cos = std::round(rad2deg(std::acos(std::clamp((double)ballCos, -1.0, 1.0))) * 100.0) / 100.0;
    double mira = (graus_sin < 0.0) ? 180.0 - (graus_cos - 180.0) : graus_cos;

    if (windOK) {
        // self.mira = fmod(360 - ((self.mira - self.wind[2]) - 360), 360)
        double t = 360.0 - ((mira - (double)windDir) - 360.0);
        mira = std::fmod(t, 360.0);
        if (mira < 0) mira += 360.0;
    }
    angle = mira; // exposto com o mesmo nome no seu viewer

    // BallBreak (Slope Break) exatamente como no Lua
    ballBreak = GameCalc::BallBreak(ballSin, ballCos, xAxis, yAxis);

    // Terreno
    terrainPercent = GameCalc::Terrain(terrainMem);

    // Spin/Curve strings
    spinStr = GameCalc::Spin(spin, spinMax);
    curveStr = GameCalc::Curve(curve, curveMax);

    // Power Bar (PB) — seu método já é igual ao Lua
    pb = GameCalc::PB(pin1, tee1, pin3, tee3, characterGrid);

    // Driver/MAP status (mantidos como você tinha)
    int tempDriverMem = 0;
    ReadAbs<int>(HexStringToUint("00E78FE0"), tempDriverMem);
    driverMem = static_cast<unsigned char>(tempDriverMem);

    ReadAbs<unsigned char>(HexStringToUint("00A47E28"), mapStatus);


}

void GameData::WriteSpin(float value) {
    if (this->pSpinBase == 0) {
        return;
    }
    uintptr_t spinAddress = this->pSpinBase + 0x1C;
    if (_SafeWriteRawValue<float>(spinAddress, value)) {

    }
    else {

    }
}
