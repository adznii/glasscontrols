using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace GlassControls
{
    // Every visible string is authored in Spanish and translated here at draw
    // time, so a new language is a row, not a call-site change. A leading
    // \u0001 marks text that must pass through untouched: profile names,
    // composed formats, anything already localized by Loc.F.
    static class Loc
    {
        public const char RawMark = '\u0001';

        public static readonly string[] Codes =
        {
            "es", "en", "pt", "fr", "de", "it",
            "ru", "ja", "ko", "zh", "tr", "ar"
        };

        public static readonly string[] Native =
        {
            "Español", "English", "Português", "Français", "Deutsch", "Italiano",
            "Русский", "日本語", "한국어", "中文", "Türkçe", "العربية"
        };

        static readonly Dictionary<string, string[]> Rows = new Dictionary<string, string[]>();
        static int _index;

        static Loc()
        {
            Build();
        }

        public static int Index { get { return _index; } }
        public static string Code { get { return Codes[_index]; } }
        public static bool Rtl { get { return Codes[_index] == "ar"; } }

        // One row: Spanish source key, then eleven translations packed in
        // language order, separated by pipes. Missing entries fall back to
        // the Spanish source so a partial row can never blank the UI.
        static void R(string es, string packed)
        {
            string[] parts = packed.Split('|');
            string[] row = new string[Codes.Length];
            row[0] = es;
            for (int i = 1; i < Codes.Length; i++)
            {
                string v = i - 1 < parts.Length ? parts[i - 1].Trim() : "";
                row[i] = v.Length > 0 ? v : es;
            }
            Rows[es] = row;
        }

        static void Build()
        {
            // ---- actions ---------------------------------------------------
            R("Adelante", "Forward|Avançar|Avancer|Vorwärts|Avanti|Вперёд|前進|전진|前进|İleri|للأمام");
            R("Atrás", "Back|Voltar|Reculer|Rückwärts|Indietro|Назад|後退|후진|后退|Geri|للخلف");
            R("Izquierda", "Left|Esquerda|Gauche|Links|Sinistra|Влево|左|왼쪽|左|Sol|لليسار");
            R("Derecha", "Right|Direita|Droite|Rechts|Destra|Вправо|右|오른쪽|右|Sağ|لليمين");
            R("Saltar", "Jump|Saltar|Sauter|Springen|Salta|Прыжок|ジャンプ|점프|跳跃|Zıpla|قفز");
            R("Agacharse", "Crouch|Agachar|S'accroupir|Ducken|Accovacciati|Присесть|しゃがむ|앉기|蹲下|Eğil|انخفاض");
            R("Correr", "Sprint|Correr|Sprinter|Sprinten|Corri|Бег|ダッシュ|달리기|冲刺|Koş|عدو");
            R("Interactuar", "Interact|Interagir|Interagir|Interagieren|Interagisci|Взаимодействие|操作|상호작용|互动|Etkileşim|تفاعل");
            R("Cámara arriba", "Camera up|Câmara cima|Caméra haut|Kamera hoch|Camera su|Камера вверх|カメラ上|카메라 위|镜头上|Kamera yukarı|الكاميرا أعلى");
            R("Cámara abajo", "Camera down|Câmara baixo|Caméra bas|Kamera runter|Camera giù|Камера вниз|カメラ下|카메라 아래|镜头下|Kamera aşağı|الكاميرا أسفل");
            R("Cámara izquierda", "Camera left|Câmara esquerda|Caméra gauche|Kamera links|Camera sinistra|Камера влево|カメラ左|카메라 왼쪽|镜头左|Kamera sol|الكاميرا يسار");
            R("Cámara derecha", "Camera right|Câmara direita|Caméra droite|Kamera rechts|Camera destra|Камера вправо|カメラ右|카메라 오른쪽|镜头右|Kamera sağ|الكاميرا يمين");

            // ---- hints -----------------------------------------------------
            R("Avanzar hacia delante", "Move forward|Avançar|Avancer|Vorwärts|Muoviti avanti|Вперёд|前に進む|앞으로 이동|向前移动|İleri|التقدم للأمام");
            R("Retroceder", "Move back|Recuar|Reculer|Rückwärts|Muoviti indietro|Назад|後ろへ|뒤로 이동|向后移动|Geri|التراجع");
            R("Desplazarse a la izquierda", "Strafe left|Mover à esquerda|Pas de côté à gauche|Nach links|Spostati a sinistra|Влево|左へ移動|왼쪽으로|向左平移|Sola kay|التحرك يسارًا");
            R("Desplazarse a la derecha", "Strafe right|Mover à direita|Pas de côté à droite|Nach rechts|Spostati a destra|Вправо|右へ移動|오른쪽으로|向右平移|Sağa kay|التحرك يمينًا");
            R("Salto", "Jump|Salto|Saut|Sprung|Salto|Прыжок|ジャンプ|점프|跳跃|Zıplama|قفز");
            R("Ponerse a cubierto", "Crouch|Agachar|S'accroupir|Ducken|Accovacciati|Присесть|しゃがむ|엎드리기|蹲下|Eğilme|الانخفاض");
            R("Esprintar", "Sprint|Correr|Sprinter|Sprinten|Scatta|Ускорение|ダッシュ|질주|冲刺|Koşma|العدو");
            R("Usar o recoger", "Use or pick up|Usar ou pegar|Utiliser ou ramasser|Benutzen/Aufheben|Usa o raccogli|Использовать/взять|使用・拾う|사용/줍기|使用或拾取|Kullan/al|الاستخدام أو الالتقاط");
            R("Inclinar la vista", "Tilt view|Inclinar vista|Incliner la vue|Blick neigen|Inclina vista|Наклон камеры|視点を傾ける|시점 기울이기|倾斜视角|Bakışı eğ|إمالة النظر");
            R("Girar la vista", "Rotate view|Girar vista|Pivoter la vue|Blick drehen|Ruota vista|Поворот камеры|視点を回す|시점 회전|旋转视角|Bakışı döndür|تدوير النظر");

            // ---- groups ----------------------------------------------------
            R("Movimiento", "Movement|Movimento|Mouvement|Bewegung|Movimento|Движение|移動|이동|移动|Hareket|الحركة");
            R("Acciones", "Actions|Ações|Actions|Aktionen|Azioni|Действия|アクション|동작|操作|Eylemler|الإجراءات");
            R("Cámara", "Camera|Câmara|Caméra|Kamera|Camera|Камера|カメラ|카메라|镜头|Kamera|الكاميرا");
            R("Desplazamiento", "Movement|Deslocamento|Déplacement|Bewegung|Spostamento|Перемещение|移動|이동|移动|Hareket|الحركة");
            R("Interacción", "Interaction|Interação|Interaction|Interaktion|Interazione|Взаимодействие|操作|상호작용|互动|Etkileşim|التفاعل");
            R("Vista", "View|Visão|Vue|Sicht|Vista|Обзор|視点|시점|镜头|Bakış|الرؤية");

            // ---- sidebar and header ---------------------------------------
            R("PERFILES", "PROFILES|PERFIS|PROFILS|PROFILE|PROFILI|ПРОФИЛИ|プロフィール|프로필|配置文件|PROFİLLER|الملفات");
            R("ROBLOX · TECLADO", "ROBLOX · KEYBOARD|ROBLOX · TECLADO|ROBLOX · CLAVIER|ROBLOX · TASTATUR|ROBLOX · TASTIERA|ROBLOX · КЛАВИАТУРА|ROBLOX · キーボード|ROBLOX · 키보드|ROBLOX · 键盘|ROBLOX · KLAVYE|ROBLOX · لوحة المفاتيح");
            R("Nuevo perfil", "New profile|Novo perfil|Nouveau profil|Neues Profil|Nuovo profilo|Новый профиль|新しいプロフィール|새 프로필|新建配置文件|Yeni profil|ملف تعريف جديد");
            R("máx. 12", "max. 12|máx. 12|max. 12|max. 12|max. 12|макс. 12|最大12|최대 12|最多 12|en fazla 12|الأقصى 12");
            R("Cómo funciona", "How it works|Como funciona|Comment ça marche|So funktioniert es|Come funziona|Как это работает|使い方|사용 방법|使用方法|Nasıl çalışır|كيف يعمل");
            R("Personalizada", "Custom|Personalizada|Personnalisée|Benutzerdefiniert|Personalizzata|Своя|カスタム|사용자 지정|自定义|Özel|مخصص");
            R("Predeterminada", "Default|Padrão|Par défaut|Standard|Predefinita|По умолчанию|既定|기본값|默认|Varsayılan|افتراضي");
            R("Renombrar", "Rename|Renomear|Renommer|Umbenennen|Rinomina|Переименовать|名前を変更|이름 변경|重命名|Yeniden adlandır|إعادة تسمية");
            R("Duplicar", "Duplicate|Duplicar|Dupliquer|Duplizieren|Duplica|Дублировать|複製|복제|复制|Çoğalt|نسخ");
            R("Eliminar", "Delete|Excluir|Supprimer|Löschen|Elimina|Удалить|削除|삭제|删除|Sil|حذف");
            R("Activar / pausar", "Enable / pause|Ativar / pausar|Activer / pause|Aktiv / Pause|Attiva / pausa|Вкл. / пауза|有効 / 一時停止|켜기 / 일시정지|启用 / 暂停|Aç / duraklat|تفعيل / إيقاف");
            R("Remapeo activo", "Remapping active|Remapeamento ativo|Remappage actif|Remapping aktiv|Rimappatura attiva|Ремаппинг активен|リマップ有効|리매핑 활성|映射已启用|Eşleme açık|إعادة التعيين مفعلة");
            R("Remapeo en pausa", "Remapping paused|Remapeamento pausado|Remappage en pause|Remapping pausiert|Rimappatura in pausa|Ремаппинг на паузе|リマップ停止中|리매핑 일시정지|映射已暂停|Eşleme duraklatıldı|إعادة التعيين متوقفة");
            R("En uso · 12 teclas", "In use · 12 keys|Em uso · 12 teclas|En usage · 12 touches|In Benutzung · 12 Tasten|In uso · 12 tasti|Используется · 12 клавиш|使用中 · 12キー|사용 중 · 12키|使用中 · 12 个按键|Kullanımda · 12 tuş|قيد الاستخدام · 12 مفتاحًا");

            // ---- keys -------------------------------------------------------
            R("Espacio", "Space|Espaço|Espace|Leertaste|Spazio|Пробел|スペース|스페이스|空格|Boşluk|مسافة");
            R("Enter", "Enter|Enter|Entrée|Eingabe|Invio|Enter|Enter|엔터|回车|Enter|إدخال");
            R("Esc", "Esc|Esc|Échap|Esc|Esc|Esc|Esc|Esc|Esc|Esc|Esc");
            R("Tab", "Tab|Tab|Tab|Tab|Tab|Tab|Tab|탭|Tab|Sekme|Tab");
            R("Retroceso", "Backspace|Backspace|Retour arrière|Rücktaste|Backspace|Backspace|バックスペース|백스페이스|退格|Geri silme|مسح");
            R("Bloq Mayús", "Caps Lock|Caps Lock|Verr. Maj.|Feststelltaste|Bloc Maiusc|Caps Lock|Caps Lock|캡스 락|大写锁定|Caps Lock|قفل الأحرف");
            R("Shift izq.", "Left Shift|Shift esq.|Maj gauche|Shift links|Shift sx|Shift лев.|左Shift|왼쪽 Shift|左 Shift|Sol Shift|Shift يسار");
            R("Shift der.", "Right Shift|Shift dir.|Maj droite|Shift rechts|Shift dx|Shift прав.|右Shift|오른쪽 Shift|右 Shift|Sağ Shift|Shift يمين");
            R("Ctrl izq.", "Left Ctrl|Ctrl esq.|Ctrl gauche|Strg links|Ctrl sx|Ctrl лев.|左Ctrl|왼쪽 Ctrl|左 Ctrl|Sol Ctrl|Ctrl يسار");
            R("Ctrl der.", "Right Ctrl|Ctrl dir.|Ctrl droite|Strg rechts|Ctrl dx|Ctrl прав.|右Ctrl|오른쪽 Ctrl|右 Ctrl|Sağ Ctrl|Ctrl يمين");
            R("Alt izq.", "Left Alt|Alt esq.|Alt gauche|Alt links|Alt sx|Alt лев.|左Alt|왼쪽 Alt|左 Alt|Sol Alt|Alt يسار");
            R("Alt der.", "Right Alt|Alt dir.|Alt droite|Alt rechts|Alt dx|Alt прав.|右Alt|오른쪽 Alt|右 Alt|Sağ Alt|Alt يمين");
            R("Win izq.", "Left Win|Win esq.|Win gauche|Win links|Win sx|Win лев.|左Win|왼쪽 Win|左 Win|Sol Win|Win يسار");
            R("Win der.", "Right Win|Win dir.|Win droite|Win rechts|Win dx|Win прав.|右Win|오른쪽 Win|右 Win|Sağ Win|Win يمين");
            R("Insert", "Insert|Insert|Inser|Einfg|Ins|Insert|Insert|Insert|插入|Ekle|إدراج");
            R("Supr", "Delete|Del|Suppr|Entf|Canc|Delete|Delete|삭제|删除|Sil|حذف");
            R("Inicio", "Home|Home|Origine|Pos1|Home|Home|Home|홈|Home|Home|الرئيسية");
            R("Fin", "End|End|Fin|Ende|Fine|End|End|End|End|End|النهاية");
            R("Re Pág", "Pg Up|Pg Up|Page préc.|Bild auf|Pag su|PgUp|Page Up|페이지 업|向上翻页|Sayfa Yukarı|صفحة أعلى");
            R("Av Pág", "Pg Dn|Pg Dn|Page suiv.|Bild ab|Pag giù|PgDn|Page Down|페이지 다운|向下翻页|Sayfa Aşağı|صفحة أسفل");
            R("Impr Pant", "PrtSc|PrtSc|Impr. écran|Druck|Stamp|Print Screen|Print Screen|프린트 스크린|屏幕截图|PrtSc|طباعة الشاشة");
            R("Bloq Num", "Num Lock|Num Lock|Verr. Num|Num|Bloc Num|Num Lock|Num Lock|넘 락|数字锁定|Num Lock|قفل الأرقام");
            R("Tecla", "Key|Tecla|Touche|Taste|Tasto|Клавиша|キー|키|按键|Tuş|مفتاح");

            // ---- dialogs ----------------------------------------------------
            R("Asignar tecla", "Assign key|Atribuir tecla|Assigner une touche|Taste zuweisen|Assegna tasto|Назначить клавишу|キーを割り当て|키 지정|分配按键|Tuş ata|تعيين مفتاح");
            R("Elige el atajo que ejecutará esta acción.", "Choose the key that runs this action.|Escolha a tecla que executará esta ação.|Choisissez la touche qui exécutera cette action.|Wähle die Taste, die diese Aktion ausführt.|Scegli il tasto che eseguirà questa azione.|Выберите клавишу для этого действия.|この操作を実行するキーを選んでください。|이 동작을 실행할 키를 선택하세요.|选择执行此操作的按键。|Bu eylemi çalıştıracak tuşu seç.|اختر المفتاح الذي ينفذ هذا الإجراء.");
            R("Cancelar", "Cancel|Cancelar|Annuler|Abbrechen|Annulla|Отмена|キャンセル|취소|取消|İptal|إلغاء");
            R("Restablecer", "Reset|Redefinir|Réinitialiser|Zurücksetzen|Ripristina|Сбросить|リセット|재설정|重置|Sıfırla|إعادة الضبط");
            R("Tecla reservada", "Reserved key|Tecla reservada|Touche réservée|Reservierte Taste|Tasto riservato|Зарезервированная клавиша|予約済みのキー|예약된 키|保留按键|Ayrılmış tuş|مفتاح محجوز");
            R("Pulsa una tecla", "Press a key|Pressione uma tecla|Appuyez sur une touche|Drücke eine Taste|Premi un tasto|Нажмите клавишу|キーを押してください|키를 누르세요|请按一个键|Bir tuşa bas|اضغط مفتاحًا");
            R("F9 activa o pausa el remapeo y no se puede asignar.", "F9 enables or pauses remapping and cannot be assigned.|F9 ativa ou pausa o remapeamento e não pode ser atribuída.|F9 active ou met en pause le remappage et ne peut pas être assignée.|F9 aktiviert oder pausiert das Remapping und kann nicht zugewiesen werden.|F9 attiva o mette in pausa la rimappatura e non può essere assegnato.|F9 включает и приостанавливает ремаппинг, её нельзя назначить.|F9はリマップの有効/一時停止で、割り当てできません。|F9는 리매핑을 켜고 끄며 지정할 수 없습니다.|F9 用于启用或暂停映射，不能分配。|F9 eşlemeyi açıp duraklatır ve atanamaz.|F9 تفعّل إعادة التعيين أو توقفها ولا يمكن تعيينها.");
            R("Esc cancela", "Esc cancels|Esc cancela|Échap annule|Esc bricht ab|Esc annulla|Esc отменяет|Escでキャンセル|Esc 취소|Esc 取消|Esc iptal|Esc يلغي");
            R("Predeterminada: {0}", "Default: {0}|Padrão: {0}|Par défaut : {0}|Standard: {0}|Predefinita: {0}|По умолчанию: {0}|既定: {0}|기본값: {0}|默认：{0}|Varsayılan: {0}|افتراضي: {0}");
            R("NOMBRE", "NAME|NOME|NOM|NAME|NOME|ИМЯ|名前|이름|名称|AD|الاسم");
            R("Nombre del perfil", "Profile name|Nome do perfil|Nom du profil|Profilname|Nome del profilo|Имя профиля|プロフィール名|프로필 이름|配置文件名称|Profil adı|اسم الملف");
            R("Máximo 22 caracteres. Se guarda al instante.", "Max 22 characters. Saved instantly.|Máx. 22 caracteres. Salvo na hora.|22 caractères max. Enregistré immédiatement.|Max. 22 Zeichen. Sofort gespeichert.|Max 22 caratteri. Salvato subito.|Максимум 22 символа. Сохраняется сразу.|最大22文字。すぐに保存されます。|최대 22자. 즉시 저장됩니다.|最多 22 个字符。即时保存。|En fazla 22 karakter. Anında kaydedilir.|22 حرفًا كحد أقصى. يُحفظ فورًا.");
            R("Escribe un nombre para el perfil.", "Enter a name for the profile.|Escreva um nome para o perfil.|Saisissez un nom pour le profil.|Gib einen Namen für das Profil ein.|Inserisci un nome per il profilo.|Введите имя профиля.|プロフィール名を入力してください。|프로필 이름을 입력하세요.|请输入配置文件名称。|Profil için bir ad yaz.|اكتب اسمًا للملف.");
            R("Guardar", "Save|Salvar|Enregistrer|Speichern|Salva|Сохранить|保存|저장|保存|Kaydet|حفظ");
            R("Eliminar perfil", "Delete profile|Excluir perfil|Supprimer le profil|Profil löschen|Elimina profilo|Удалить профиль|プロフィールを削除|프로필 삭제|删除配置文件|Profili sil|حذف الملف التعريفي");
            R("La acción no se puede deshacer.", "This action cannot be undone.|A ação não pode ser desfeita.|Cette action est irréversible.|Diese Aktion kann nicht rückgängig gemacht werden.|L'azione non può essere annullata.|Это действие нельзя отменить.|この操作は元に戻せません。|이 작업은 되돌릴 수 없습니다.|此操作无法撤销。|Bu işlem geri alınamaz.|لا يمكن التراجع عن هذا الإجراء.");
            R("¿Eliminar «{0}»?", "Delete “{0}”?|Excluir «{0}»?|Supprimer « {0} » ?|«{0}» löschen?|Eliminare «{0}»?|Удалить «{0}»?|「{0}」を削除しますか?|«{0}»을(를) 삭제할까요?|删除「{0}」？|«{0}» silinsin mi?|حذف «{0}»؟");
            R("Se perderán todos sus atajos personalizados. Los demás perfiles no se tocan.", "All its custom shortcuts will be lost. Other profiles are untouched.|Todos os atalhos personalizados serão perdidos. Os outros perfis não são afetados.|Tous ses raccourcis personnalisés seront perdus. Les autres profils restent intacts.|Alle eigenen Kürzel gehen verloren. Andere Profile bleiben unberührt.|Tutte le sue scorciatoie personalizzate andranno perse. Gli altri profili non vengono toccati.|Все его настраиваемые сочетания будут потеряны. Остальные профили не затрагиваются.|このプロフィールのカスタムキーは失われます。他のプロフィールは変更されません。|이 프로필의 사용자 지정 단축키가 사라집니다. 다른 프로필은 그대로입니다.|其所有自定义快捷键将丢失。其他配置文件不受影响。|Tüm özel kısayolları kaybolacak. Diğer profiller etkilenmez.|ستفقد جميع اختصاراتها المخصصة. الملفات الأخرى لا تتأثر.");
            R("Esta acción elimina el perfil de este equipo.", "This removes the profile from this PC.|Isto remove o perfil deste PC.|Ceci supprime le profil de ce PC.|Dies entfernt das Profil von diesem PC.|Questo rimuove il profilo da questo PC.|Профиль будет удалён с этого компьютера.|このプロフィールをこのPCから削除します。|이 PC에서 프로필을 삭제합니다.|将此配置文件从此电脑删除。|Bu profil bu bilgisayardan silinir.|يزيل هذا الملف من هذا الجهاز.");
            R("Renombrar perfil", "Rename profile|Renomear perfil|Renommer le profil|Profil umbenennen|Rinomina profilo|Переименовать профиль|プロフィール名を変更|프로필 이름 변경|重命名配置文件|Profili yeniden adlandır|إعادة تسمية الملف");
            R("El nombre se guarda en cuanto confirmas.", "The name is saved as soon as you confirm.|O nome é salvo assim que confirmar.|Le nom est enregistré dès que vous confirmez.|Der Name wird beim Bestätigen gespeichert.|Il nome viene salvato appena confermi.|Имя сохраняется сразу после подтверждения.|確定するとすぐに保存されます。|확인하는 즉시 저장됩니다.|确认后立即保存。|Onayladığınız an kaydedilir.|يُحفظ الاسم فور التأكيد.");

            // ---- toasts and composed formats --------------------------------
            R("Límite de 12 perfiles alcanzado", "12-profile limit reached|Limite de 12 perfis atingido|Limite de 12 profils atteinte|Limit von 12 Profilen erreicht|Limite di 12 profili raggiunto|Достигнут лимит в 12 профилей|プロフィールは12個までです|프로필은 12개까지입니다|已达 12 个配置文件上限|12 profil sınırına ulaşıldı|تم بلوغ حد 12 ملفًا");
            R("Perfil «{0}» creado", "Profile “{0}” created|Perfil «{0}» criado|Profil « {0} » créé|Profil «{0}» erstellt|Profilo «{0}» creato|Профиль «{0}» создан|「{0}」を作成しました|«{0}» 생성됨|已创建配置文件「{0}」|«{0}» profili oluşturuldu|تم إنشاء الملف «{0}»");
            R("Perfil renombrado", "Profile renamed|Perfil renomeado|Profil renommé|Profil umbenannt|Profilo rinominato|Профиль переименован|プロフィール名を変更しました|프로필 이름 변경됨|配置文件已重命名|Profil yeniden adlandırıldı|تمت إعادة تسمية الملف");
            R("Perfil duplicado", "Profile duplicated|Perfil duplicado|Profil dupliqué|Profil dupliziert|Profilo duplicato|Профиль скопирован|プロフィールを複製しました|프로필 복제됨|配置文件已复制|Profil çoğaltıldı|تم نسخ الملف");
            R("Debe quedar al menos un perfil", "At least one profile must remain|Deve restar pelo menos um perfil|Il doit rester au moins un profil|Mindestens ein Profil muss bleiben|Deve restare almeno un profilo|Должен остаться хотя бы один профиль|プロフィールは最低1つ必要です|프로필이 최소 하나 필요합니다|必须至少保留一个配置文件|En az bir profil kalmalı|يجب بقاء ملف واحد على الأقل");
            R("Perfil eliminado", "Profile deleted|Perfil excluído|Profil supprimé|Profil gelöscht|Profilo eliminato|Профиль удалён|プロフィールを削除しました|프로필 삭제됨|配置文件已删除|Profil silindi|تم حذف الملف");
            R("F9 está reservada", "F9 is reserved|F9 está reservada|F9 est réservée|F9 ist reserviert|F9 è riservata|F9 зарезервирована|F9は予約されています|F9는 예약되어 있습니다|F9 已被保留|F9 ayrılmıştır|F9 محجوز");
            R("Esa tecla ya está asignada", "That key is already assigned|Essa tecla já está atribuída|Cette touche est déjà assignée|Diese Taste ist bereits zugewiesen|Quel tasto è già assegnato|Эта клавиша уже назначена|このキーは既に割り当てられています|이 키는 이미 지정되어 있습니다|该按键已分配|Bu tuş zaten atanmış|هذا المفتاح معين بالفعل");
            R("No se pudo guardar el perfil", "Could not save the profile|Não foi possível salvar o perfil|Impossible d'enregistrer le profil|Profil konnte nicht gespeichert werden|Impossibile salvare il profilo|Не удалось сохранить профиль|プロフィールを保存できませんでした|프로필을 저장할 수 없습니다|无法保存配置文件|Profil kaydedilemedi|تعذر حفظ الملف");

            // ---- main window text -------------------------------------------
            R("Solo actúa con Roblox al frente.", "Only works with Roblox in front.|Só age com o Roblox à frente.|N'agit que lorsque Roblox est au premier plan.|Wirkt nur, wenn Roblox im Vordergrund ist.|Agisce solo con Roblox in primo piano.|Работает, только когда Roblox активен.|Robloxが前面のときだけ動作します。|Roblox가 앞에 있을 때만 작동합니다.|仅在 Roblox 处于前台时生效。|Yalnızca Roblox öndeyken çalışır.|يعمل فقط عندما يكون Roblox في المقدمة.");
            R("Pulsa F9 para activar o pausar.", "Press F9 to enable or pause.|Pressione F9 para ativar ou pausar.|Appuyez sur F9 pour activer ou mettre en pause.|F9 zum Aktivieren oder Pausieren drücken.|Premi F9 per attivare o mettere in pausa.|F9 — включить или приостановить.|F9で有効/一時停止します。|F9로 켜거나 일시정지합니다.|按 F9 启用或暂停。|Etkinleştirmek veya duraklatmak için F9.|اضغط F9 للتفعيل أو الإيقاف.");
            R("Clic en una tecla para cambiarla.", "Click a key to change it.|Clique numa tecla para alterá-la.|Cliquez sur une touche pour la changer.|Klicke auf eine Taste, um sie zu ändern.|Clicca un tasto per cambiarlo.|Нажмите клавишу, чтобы изменить её.|キーをクリックして変更します。|키를 클릭해 변경하세요.|点击按键进行更改。|Değiştirmek için bir tuşa tıkla.|انقر على مفتاح لتغييره.");
            R("Clic en una tecla para cambiarla · F9 activa o pausa", "Click a key to change it · F9 enables or pauses|Clique numa tecla para alterá-la · F9 ativa ou pausa|Cliquez sur une touche pour la changer · F9 active ou met en pause|Klicke auf eine Taste zum Ändern · F9 aktiviert oder pausiert|Clicca un tasto per cambiarlo · F9 attiva o mette in pausa|Нажмите клавишу, чтобы изменить · F9 включает или приостанавливает|キーをクリックして変更 · F9で有効/一時停止|키를 클릭해 변경 · F9로 켜기/일시정지|点击按键更改 · F9 启用或暂停|Değiştirmek için tuşa tıkla · F9 açıp duraklatır|انقر على مفتاح للتغيير · F9 تفعّل أو توقف");
            R("Atajo global: F9", "Global shortcut: F9|Atalho global: F9|Raccourci global : F9|Globaler Shortcut: F9|Scorciatoia globale: F9|Глобальная комбинация: F9|グローバルショートカット: F9|전역 단축키: F9|全局快捷键：F9|Genel kısayol: F9|اختصار عام: F9");
            R("F9 para reanudar", "F9 to resume|F9 para retomar|F9 pour reprendre|F9 zum Fortsetzen|F9 per riprendere|F9 — продолжить|F9で再開|F9로 재개|按 F9 恢复|Devam için F9|F9 للاستئناف");
            R("Remapeo en vivo", "Remapping live|Remapeamento ao vivo|Remappage en direct|Remapping live|Rimappatura attiva|Ремаппинг в реальном времени|リマップ実行中|리매핑 실행 중|映射实时生效|Eşleme canlı|إعادة تعيين مباشرة");
            R("Roblox en segundo plano", "Roblox in background|Roblox em segundo plano|Roblox en arrière-plan|Roblox im Hintergrund|Roblox in background|Roblox в фоне|Robloxはバックグラウンド|Roblox가 백그라운드|Roblox 在后台|Roblox arka planda|Roblox في الخلفية");
            R("Roblox no está abierto", "Roblox is not open|Roblox não está aberto|Roblox n'est pas lancé|Roblox ist nicht geöffnet|Roblox non è aperto|Roblox не запущен|Robloxが起動していません|Roblox가 실행 중이 아닙니다|Roblox 未打开|Roblox açık değil|Roblox غير مفتوح");
            R("Remapeo en pausa · Pulsa F9 para reanudar.", "Remapping paused · Press F9 to resume|Remapeamento pausado · Pressione F9 para retomar|Remappage en pause · Appuyez sur F9 pour reprendre|Remapping pausiert · F9 zum Fortsetzen|Rimappatura in pausa · Premi F9 per riprendere|Ремаппинг на паузе · F9 — продолжить|リマップ停止中 · F9で再開|리매핑 일시정지 · F9로 재개|映射已暂停 · 按 F9 恢复|Eşleme duraklatıldı · Devam için F9|إعادة التعيين متوقفة · اضغط F9 للاستئناف");
            R("Perfil «{0}» activo · Roblox al frente.", "Profile “{0}” active · Roblox in front.|Perfil «{0}» ativo · Roblox à frente.|Profil « {0} » actif · Roblox au premier plan.|Profil «{0}» aktiv · Roblox im Vordergrund.|Profilo «{0}» attivo · Roblox in primo piano.|Профиль «{0}» активен · Roblox на переднем плане.|「{0}」有効 · Robloxが前面|«{0}» 활성 · Roblox가 앞에 있음|配置文件「{0}」生效 · Roblox 在前台|«{0}» etkin · Roblox önde|الملف «{0}» مفعّل · Roblox في المقدمة");
            R("Roblox está abierto. Vuelve al juego para que el perfil actúe.", "Roblox is open. Return to the game for the profile to act.|O Roblox está aberto. Volte ao jogo para o perfil atuar.|Roblox est lancé. Revenez au jeu pour que le profil agisse.|Roblox ist geöffnet. Kehre zum Spiel zurück, damit das Profil wirkt.|Roblox è aperto. Torna al gioco perché il profilo agisca.|Roblox открыт. Вернитесь в игру, чтобы профиль работал.|Robloxは起動中です。ゲームに戻るとプロフィールが作動します。|Roblox가 열려 있습니다. 게임으로 돌아가면 프로필이 작동합니다.|Roblox 已打开。回到游戏即可让配置文件生效。|Roblox açık. Profilin çalışması için oyuna dön.|Roblox مفتوح. عد إلى اللعبة ليعمل الملف.");
            R("Abre Roblox para que el perfil actúe.", "Open Roblox for the profile to act.|Abra o Roblox para o perfil atuar.|Lancez Roblox pour que le profil agisse.|Öffne Roblox, damit das Profil wirkt.|Apri Roblox perché il profilo agisca.|Откройте Roblox, чтобы профиль работал.|Robloxを起動するとプロフィールが作動します。|Roblox를 열면 프로필이 작동합니다.|打开 Roblox 即可让配置文件生效。|Profilin çalışması için Roblox'u aç.|افتح Roblox ليعمل الملف.");
            R("Perfil {0}", "Profile {0}|Perfil {0}|Profil {0}|Profil {0}|Profilo {0}|Профиль {0}|プロフィール {0}|프로필 {0}|配置文件 {0}|Profil {0}|الملف {0}");
            R("Perfil «{0}»", "Profile “{0}”|Perfil «{0}»|Profil « {0} »|Profil «{0}»|Profilo «{0}»|Профиль «{0}»|「{0}」|«{0}» 프로필|配置文件「{0}」|«{0}» profili|الملف «{0}»");
        }

        // ------------------------------------------------------------ translate

        public static string Tr(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            if (s[0] == RawMark) return s.Substring(1);
            string[] row;
            if (Rows.TryGetValue(s, out row)) return row[_index];
            return s;
        }

        // Marks text as already final: names, composed formats, anything that
        // must not be looked up again by the draw layer.
        public static string Raw(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return RawMark + s;
        }

        // Translates a format pattern, applies the arguments, and marks the
        // result raw so profile names inside it survive translation.
        public static string F(string pattern, params object[] args)
        {
            string[] row;
            string fmt = Rows.TryGetValue(pattern, out row) ? row[_index] : pattern;
            return Raw(string.Format(fmt, args));
        }

        public static bool IsRtlText(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c >= '\u0590' && c <= '\u08FF') return true;
            }
            return false;
        }

        // ------------------------------------------------------------ settings

        static string SettingsPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "GlassControls", "settings.dat");
            }
        }

        // Returns the stored code, or null on first run. A malformed file is
        // treated as first run rather than a crash.
        public static string LoadCode()
        {
            try
            {
                if (!File.Exists(SettingsPath)) return null;
                string[] lines = File.ReadAllLines(SettingsPath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (line.StartsWith("LANG ", StringComparison.Ordinal))
                    {
                        string code = line.Substring(5).Trim().ToLowerInvariant();
                        for (int k = 0; k < Codes.Length; k++)
                        {
                            if (Codes[k] == code)
                            {
                                _index = k;
                                return code;
                            }
                        }
                    }
                }
            }
            catch (Exception) { }
            return null;
        }

        public static void Save(int index)
        {
            if (index < 0 || index >= Codes.Length) return;
            _index = index;
            try
            {
                string dir = Path.GetDirectoryName(SettingsPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.WriteAllText(SettingsPath, "LANG " + Codes[index] + "\r\n", new UTF8Encoding(false));
            }
            catch (Exception) { }
        }
    }
}
