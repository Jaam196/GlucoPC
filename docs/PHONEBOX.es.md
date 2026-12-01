<p align="center"><a href="PHONEBOX.md">English</a> · <b>Español</b></p>

# 📱 Ver la glucosa en un móvil Android con PhoneBox (opcional)

Desde la versión 2.5, GlucoPC puede enviar tu glucosa y tus alarmas a un **móvil Android viejo** que tengas encima de la mesa, convertido en una pantalla extra con **[PhoneBox](https://github.com/ersinkoc/phonebox)**.

Es **totalmente opcional** y viene **desactivado**: si no lo activas, GlucoPC funciona exactamente igual que antes.

> PhoneBox es un proyecto libre (licencia MIT) de **[@ersinkoc](https://github.com/ersinkoc)**, independiente de GlucoPC. Gracias por crearlo. 💙

---

## Cómo funciona

```
Tu sensor (LibreLinkUp, Dexcom, Medtrum, Nightscout)
        │  GlucoPC lo lee como siempre
        ▼
GlucoPC (en tu PC)
        │  deja cada lectura nueva en PhoneBox, dentro del mismo PC
        ▼
PhoneBox (en tu PC)
        │  la envía por el cable USB (o por Wi-Fi)
        ▼
Tu móvil Android (pantalla completa)
```

- GlucoPC **sigue haciendo todo** (leer los datos, las alarmas, el overlay). PhoneBox solo hace de **pantalla extra**.
- GlucoPC habla con PhoneBox en `http://127.0.0.1:8765`, que es **tu propio PC**: tus datos de glucosa **no salen a internet** por esto.
- Si PhoneBox está cerrado, GlucoPC lo ignora y sigue funcionando igual.

### Qué se ve en el móvil

| | |
|---|---|
| **Valor de glucosa** | en grande, con la unidad (mg/dL o mmol/L, la misma que en GlucoPC) |
| **Color** | 🟢 verde dentro de tu rango objetivo · 🟡 amarillo fuera del rango · 🔴 rojo en *Muy baja* o *Muy alta* (los niveles de tus alarmas) |
| **Debajo** | flecha de tendencia, delta y hora de la lectura |
| **Alarmas** | cuando GlucoPC da una alarma, el móvil **vibra, enciende la pantalla** y muestra el aviso |
| **Datos antiguos** | si no llegan datos nuevos, el valor **desaparece** del móvil cuando pasa el tiempo de *dato antiguo* de GlucoPC (10 min por defecto), para que nunca veas un número viejo como si fuera actual |

---

## Qué necesitas

- Un **PC con Windows 10 u 11** (x64 o ARM64) con **GlucoPC 2.5** o más nuevo.
- Un **móvil Android 5.0 o superior** (mejor Android 6 o más) y un **cable USB de datos** (algunos cables solo cargan). También puede ir por Wi-Fi.

---

## Paso 1 · Instalar PhoneBox en el PC

Abre una ventana normal de **PowerShell** (no "Ejecutar como administrador") y pega:

```powershell
irm https://raw.githubusercontent.com/ersinkoc/phonebox/main/setup.ps1 | iex
```

El instalador descarga PhoneBox, comprueba que el archivo es el original, te ofrece instalar **adb** (la herramienta de Google para conectar el móvil por USB) y al final abre la configuración de PhoneBox en el navegador.

> ⚠ PhoneBox aún **no está firmado digitalmente**, así que Windows SmartScreen o el antivirus pueden avisar. Más información, otras formas de instalarlo y cómo desinstalarlo: [guía de instalación de PhoneBox](https://github.com/ersinkoc/phonebox/blob/main/docs/SETUP.md).

## Paso 2 · Conectar el móvil

**Por USB (recomendado):**

1. En el móvil: **Ajustes → Información del teléfono** y toca **Número de compilación** 7 veces para activar las *Opciones de desarrollador*.
2. **Ajustes → Sistema → Opciones de desarrollador** y activa **Depuración USB**.
   En Xiaomi / Redmi / POCO activa también **Instalar vía USB**.
3. Conecta el móvil al PC con el cable y **desbloquea la pantalla**.
4. Cuando aparezca **"¿Permitir depuración USB?"**, marca *Permitir siempre desde este ordenador* y pulsa **Permitir**.
5. Si el instalador del paso 1 no instaló la app en el móvil, abre la configuración de PhoneBox (`http://127.0.0.1:8765`) y pulsa **Settings → General → Install the phone app**.

**Solo por Wi-Fi:** sigue las instrucciones de [Wi-Fi y Tailscale de PhoneBox](https://github.com/ersinkoc/phonebox/blob/main/docs/SETUP.md#wi-fi--tailscale).

## Paso 3 · Añadir la página "Glucosa" en PhoneBox

1. Descarga **[phonebox-glucosa.json](phonebox-glucosa.json)** (botón *Download raw file* en GitHub).
2. Abre la configuración de PhoneBox: `http://127.0.0.1:8765` (o doble clic en el icono de PhoneBox de la bandeja).
3. Ve a **Pages**, pulsa **Import**, elige `phonebox-glucosa.json` y pulsa **Save**.

Así tendrás una página **Glucosa 🩸** con el valor en grande, un reloj y la lista de avisos.

<details>
<summary><b>Prefiero añadir el widget a mano</b></summary>

En **Pages**, en la página que quieras, añade el widget **Pushed value** (categoría *Web & data*) y ponle:

- **Key:** `glucosa`
- **Style:** *Big value*

Opcional: añade también el widget **Notifications** para ver las últimas alarmas.
</details>

## Paso 4 · Activar el envío en GlucoPC

En GlucoPC, abre la página **General**, busca la sección **Enviar al móvil (PhoneBox)** y activa **"Enviar la glucosa y las alarmas a PhoneBox"**.

Al activarlo se envía enseguida el último valor (si es reciente). A partir de ahí, cada lectura nueva aparece en el móvil en unos segundos. **¡Listo!** 🎉

---

## Varias personas

Si sigues a varias personas (página **Personas** de GlucoPC), cada una se envía con su propia clave:

| Persona | Key del widget |
|---|---|
| Persona principal | `glucosa` |
| Segunda persona | `glucosa-2` |
| Tercera persona | `glucosa-3` |
| … | … |

Añade un widget **Pushed value** por persona con su key. Las alarmas de todas llegan al widget **Notifications** con el nombre de la persona.

## Problemas frecuentes

| Problema | Qué hacer |
|---|---|
| El widget dice que no hay datos | Comprueba que la opción de GlucoPC está **activada**, que PhoneBox está **abierto** (icono en la bandeja) y que la **key** del widget es `glucosa`. Espera a la siguiente lectura (1–5 min). |
| El valor aparece y luego desaparece | GlucoPC no está recibiendo datos nuevos del sensor (mira el panel de GlucoPC). Es a propósito: el móvil no muestra datos antiguos. |
| El móvil no aparece en PhoneBox | Revisa el cable (que sea de datos), que la **depuración USB** esté activada y que hayas pulsado **Permitir** en el móvil. |
| Aviso "WebView desactualizado" en el móvil | Actualiza *Android System WebView* desde Google Play. En móviles muy antiguos (Android 5) puede no haber actualización: el panel funciona igual, pero algunos widgets pueden verse peor escalados. |
| Quiero dejar de usarlo | Desactiva la opción en GlucoPC. Para quitar PhoneBox: [desinstalar PhoneBox](https://github.com/ersinkoc/phonebox/blob/main/docs/SETUP.md). |

## Privacidad

- GlucoPC solo envía a PhoneBox **en tu propio PC** (`127.0.0.1`): el valor, la unidad, la flecha, el delta, la hora, el nombre de la persona (si sigues a varias) y el tipo de alarma. **Nunca** envía tus contraseñas ni tus cuentas.
- PhoneBox lo pasa al móvil por USB, o por tu red local si activas el Wi-Fi. Qué conexiones hace PhoneBox: [PRIVACY.md de PhoneBox](https://github.com/ersinkoc/phonebox/blob/main/PRIVACY.md).

> ⚠ **GlucoPC no es un dispositivo médico.** El móvil es solo una pantalla de comodidad: no tomes decisiones de tratamiento solo con estos datos.
