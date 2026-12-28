using System;
using System.IO;

namespace Purrsor {
    enum Coat { Black, Ginger, White }

    sealed class Language {
        public readonly string Code,Name,LanguageTitle,CoatTitle,SizeTitle,NapTitle,FpsTitle,Unit;
        public readonly string Test,Dot,DotInfo,Sound,SoundInfo,Pause,Resume,Paused,Footer,Settings,Exit,Running,PointerError,MouseError;
        public readonly string[] Coats,Sizes,Status;
        Language(string code,string name,string labels,string colors,string sizes,string actions,string hints,string tray) {
            Code=code;Name=name;
            string[] l=labels.Split('|');
            LanguageTitle=l[0];CoatTitle=l[1];SizeTitle=l[2];NapTitle=l[3];FpsTitle=l[4];Unit=l[5];
            Coats=colors.Split('|');Sizes=sizes.Split('|');Status=actions.Split('|');
            string[] h=hints.Split('|');Test=h[0];Dot=h[1];DotInfo=h[2];Sound=h[3];SoundInfo=h[4];Footer=h[5];
            string[] m=tray.Split('|');Pause=m[0];Resume=m[1];Paused=m[2];Settings=m[3];Exit=m[4];Running=m[5];PointerError=m[6];MouseError=m[7];
        }
        public static readonly Language[] All={
            new Language("tr","Türkçe","Dil|Kedi rengi|Boyut|Uykuya geçiş|Kare hızı|sn",
                "Siyah|Sarman|Beyaz","Küçük|Orta|Büyük",
                "Bekliyor|Yürüyor|Koşuyor|Sol pati|Sağ pati|Çift pati|Sürüklüyor|Takla atıyor|Mırlıyor|Başı döndü|Oturuyor|Yükleniyor|Uyuyor|Uyanıyor|Miyav!",
                "Miyavı dene|Nokta imleci|Kapalıyken Windows oku görünür.|Miyav sesi|Ses değişince balona miyav sesi eşlik eder.|Pencereyi kapatınca sistem tepsisinde çalışır.",
                "Duraklat|Devam et|Duraklatıldı|Ayarlar…|Çıkış|purrsor çalışıyor. Ayarlar için tepsideki kediye çift tıkla.|Nokta etkinleştirilemedi. Windows oku kullanılacak.|Fare girişi başlatılamadı."),
            new Language("en","English","Language|Coat|Size|Sleep after|Frame rate|s",
                "Black|Ginger|White","Small|Medium|Large",
                "Idle|Walking|Running|Left paw|Right paw|Both paws|Dragging|Rolling|Purring|Dizzy|Sitting|Loading|Sleeping|Waking up|Meow!",
                "Try a meow|Dot cursor|Turn off to keep the Windows arrow.|Meow sound|Play a meow when the volume changes.|Close this window to keep running in the system tray.",
                "Pause|Resume|Paused|Settings…|Quit|purrsor is running. Double-click the tray cat for settings.|Dot unavailable. Using the Windows arrow.|Could not start mouse input."),
            new Language("de","Deutsch","Sprache|Fellfarbe|Größe|Schlafen nach|Bildrate|s",
                "Schwarz|Rot|Weiß","Klein|Mittel|Groß",
                "Wartet|Geht|Rennt|Linke Pfote|Rechte Pfote|Beide Pfoten|Zieht|Rollt|Schnurrt|Schwindelig|Sitzt|Lädt|Schläft|Wacht auf|Miau!",
                "Miau testen|Punktzeiger|Ausgeschaltet bleibt der Windows-Pfeil sichtbar.|Miauen|Miaut bei Änderung der Lautstärke.|Nach dem Schließen läuft die App im Infobereich weiter.",
                "Pausieren|Fortsetzen|Pausiert|Einstellungen…|Beenden|purrsor läuft. Doppelklick auf die Katze im Infobereich öffnet die Einstellungen.|Punkt nicht verfügbar. Der Windows-Pfeil bleibt sichtbar.|Mauseingabe konnte nicht gestartet werden."),
            new Language("es","Español","Idioma|Pelaje|Tamaño|Dormir tras|Fotogramas|s",
                "Negro|Naranja|Blanco","Pequeño|Mediano|Grande",
                "En reposo|Caminando|Corriendo|Pata izquierda|Pata derecha|Ambas patas|Arrastrando|Rodando|Ronroneando|Mareado|Sentado|Cargando|Durmiendo|Despertando|¡Miau!",
                "Probar maullido|Cursor de punto|Desactívalo para ver la flecha de Windows.|Maullido|Maúlla al cambiar el volumen.|Al cerrar la ventana, la app sigue en la bandeja del sistema.",
                "Pausar|Reanudar|En pausa|Ajustes…|Salir|purrsor está activo. Haz doble clic en el gato de la bandeja para ver los ajustes.|Punto no disponible. Se usará la flecha de Windows.|No se pudo iniciar la entrada del ratón."),
            new Language("fr","Français","Langue|Pelage|Taille|Veille après|Fréquence|s",
                "Noir|Roux|Blanc","Petit|Moyen|Grand",
                "Au repos|Marche|Court|Patte gauche|Patte droite|Deux pattes|Glisse|Roule|Ronronne|Étourdi|Assis|Chargement|Dort|Se réveille|Miaou !",
                "Tester le miaulement|Curseur en point|Désactivez-le pour garder la flèche Windows.|Miaulement|Miaule quand le volume change.|Une fois la fenêtre fermée, l’appli reste dans la zone de notification.",
                "Pause|Reprendre|En pause|Réglages…|Quitter|purrsor est actif. Double-cliquez sur le chat de la zone de notification pour ouvrir les réglages.|Point indisponible. La flèche Windows reste visible.|Impossible de lire les entrées de la souris."),
            new Language("it","Italiano","Lingua|Colore|Dimensione|Riposo dopo|Fotogrammi|s",
                "Nero|Rosso|Bianco","Piccolo|Medio|Grande",
                "In attesa|Cammina|Corre|Zampa sinistra|Zampa destra|Due zampe|Trascina|Rotola|Fa le fusa|Stordito|Seduto|Caricamento|Dorme|Si sveglia|Miao!",
                "Prova il miagolio|Cursore a punto|Disattiva per usare la freccia di Windows.|Miagolio|Miagola quando cambia il volume.|Se chiudi la finestra, l’app resta nell’area di notifica.",
                "Pausa|Riprendi|In pausa|Impostazioni…|Esci|purrsor è attivo. Fai doppio clic sul gatto nell’area di notifica per le impostazioni.|Punto non disponibile. Verrà usata la freccia di Windows.|Impossibile leggere il mouse.")
        };
    }

    sealed class Options {
        public int Size=1,Nap=1,Fps=1;
        public Coat Coat;
        public Language Lang=Language.All[1];
        public bool Audio=true,Dot=true;
        static readonly int[] pixels={40,56,76},delays={5,12,30},rates={30,60,120};
        public int Pixels {get{return pixels[Size];}}
        public int Seconds {get{return delays[Nap];}}
        public int Rate {get{return rates[Fps];}}
        readonly string path;
        public Options(string file=null) {
            path=file??Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"purrsor.ini");
            string ui=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            foreach(var lang in Language.All)if(lang.Code==ui)Lang=lang;
        }
        public void Read() {
            try {
                if(!File.Exists(path))return;
                foreach(string line in File.ReadAllLines(path)) {
                    string[] s=line.Split('=');int n;
                    if(s.Length!=2)continue;
                    if(s[0]=="language") { foreach(var l in Language.All)if(s[1]==l.Code)Lang=l;continue; }
                    if(!Int32.TryParse(s[1],out n)||n<0||n>2)continue;
                    switch(s[0]) {
                        case "size":Size=n;break; case "nap":Nap=n;break;
                        case "orange":Coat=n==1?Coat.Ginger:Coat.Black;break;
                        case "coat":Coat=(Coat)n;break;case "fps":Fps=n;break;
                        case "audio":Audio=n==1;break; case "dot":Dot=n==1;break;
                    }
                }
            } catch(IOException){}catch(UnauthorizedAccessException){}
        }
        public void Save() {
            try {File.WriteAllLines(path,new[]{"size="+Size,"nap="+Nap,"coat="+(int)Coat,"audio="+(Audio?1:0),"dot="+(Dot?1:0),"language="+Lang.Code,"fps="+Fps});}
            catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
}
