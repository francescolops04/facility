<?php
declare(strict_types=1);
// The public endpoint accepts anonymous, bounded play traces. The database is outside public_html.
header('Cache-Control: no-store');
function stopWith(int $code): void { http_response_code($code); exit; }
if ($_SERVER['REQUEST_METHOD'] === 'GET' && ($_GET['capability'] ?? '') === 'study-v2') {
    header('Content-Type: text/plain; charset=utf-8');
    echo 'facility-study-v2';
    exit;
}
if ($_SERVER['REQUEST_METHOD'] !== 'POST') stopWith(405);
if (strtolower(trim(explode(';', $_SERVER['CONTENT_TYPE'] ?? '')[0])) !== 'application/json') stopWith(415);
$raw = file_get_contents('php://input', false, null, 0, 262145);
if ($raw === false) stopWith(400);
if (strlen($raw) > 262144) stopWith(413);
$b = json_decode($raw, true, 16);
if (!is_array($b) || !is_int($b['schema'] ?? null) || !is_string($b['session'] ?? null) ||
    !preg_match('/^[0-9a-f]{32}$/D', $b['session']) || !is_int($b['sequence'] ?? null)) stopWith(400);

function validateStudy(array $packet): void {
    if (count($packet) !== 5 || !is_string($packet['record'] ?? null)) stopWith(400);
    $record = json_decode($packet['record'], true, 12);
    if (!is_array($record) || ($record['session'] ?? null) !== $packet['session']) stopWith(400);
    $number = $record['number'] ?? null;
    $sequence = $packet['sequence'];
    switch ($packet['kind'] ?? null) {
        case 'trial':
            if ($sequence < 1 || $sequence > 8 || $number !== $sequence ||
                ($record['simulated'] ?? null) !== false ||
                !in_array($record['outcome'] ?? null, ['found','timeout','interrupted','audio_error'], true) ||
                !is_array($record['trajectory'] ?? null) || count($record['trajectory']) > 1000) stopWith(400);
            break;
        case 'survey':
            if ($sequence !== 9) stopWith(400);
            foreach (['directionClarity','distanceClarity','roomDifference','involvement'] as $key)
                if (!is_int($record[$key] ?? null) || $record[$key] < 1 || $record[$key] > 5) stopWith(400);
            break;
        case 'listening':
            if (!is_int($number) || $number < 1 || $number > 8 || $sequence !== 10 + $number ||
                !in_array($record['heardGuide'] ?? null, ['non_sentito','sentito_con_difficolta','sentito_chiaramente'], true) ||
                !in_array($record['heardOtherSound'] ?? null, [1,2,3], true)) stopWith(400);
            return;
        default: stopWith(400);
    }
    if (($record['protocol'] ?? null) !== 'pump-2x2x2-v2' || ($record['schemaVersion'] ?? null) !== 2 ||
        ($record['expectedTrials'] ?? null) !== 8 ||
        !is_int($record['schedule'] ?? null) || $record['schedule'] < 0 || $record['schedule'] > 7 ||
        !is_array($record['assignedOrder'] ?? null) || count($record['assignedOrder']) !== 8) stopWith(400);
}

function validateGameplay(array $b, string $raw): void {
    if (strlen($raw) > 32768) stopWith(413);
    if ($b['sequence'] < 0 || $b['sequence'] > 72000 || !is_array($b['events'] ?? null) ||
        count($b['events']) < 1 || count($b['events']) > 96) stopWith(400);
    $events = ['inizio','posizione','zona','interazione_errata','ripristino','porta_socchiusa','porta_aperta','fine','riavvio','chiusura','avvio_prova_T','pausa','ripresa','fusibile_raccolto','ritorno_menu','uscita','turbina_avviata','sportello_filtro_aperto','filtro_ventilazione_rimosso','pressione_scaricata','valvola_errata','raggiunto_all_uscita'];
    $zones = ['guardiola','officina','ventilazione','pompe','generatore','uscita'];
    foreach ($b['events'] as $e) {
        if (!is_array($e) || !in_array($e['evento'] ?? null,$events,true) || !in_array($e['zona'] ?? null,$zones,true)) stopWith(400);
        foreach (['t','x','z','yaw','avanti','destra','distanza','occlusione','sx','dx','bersaglioX','bersaglioZ'] as $key) {
            $v=$e[$key] ?? null;
            if ((!is_int($v) && !is_float($v)) || !is_finite((float)$v)) stopWith(400);
        }
        if (!is_int($e['fase'] ?? null) || $e['fase']<0 || $e['fase']>3 || !is_bool($e['corre'] ?? null) || !is_bool($e['misuraAudio'] ?? null)) stopWith(400);
        if (count($e)!==17) stopWith(400);
    }
    if (count($b)!==4) stopWith(400);
}

switch ($b['schema'] ?? null) {
    case 1: validateGameplay($b, $raw); $table = 'chunks'; break;
    case 2: validateStudy($b); $table = 'study_chunks'; break;
    default: stopWith(400);
}
try {
    $root=realpath($_SERVER['DOCUMENT_ROOT']);
    if (!$root) stopWith(503);
    $dir=dirname($root).'/facility-private';
    if (!is_dir($dir) && !mkdir($dir,0700) && !is_dir($dir)) stopWith(503);
    $db=new PDO('sqlite:'.$dir.'/sessioni.sqlite',null,null,[PDO::ATTR_ERRMODE=>PDO::ERRMODE_EXCEPTION]);
    $db->exec('PRAGMA busy_timeout=5000');
    $db->exec("CREATE TABLE IF NOT EXISTS $table(session TEXT, sequence INTEGER, received TEXT, payload TEXT, PRIMARY KEY(session,sequence))");
    $put=$db->prepare("INSERT OR IGNORE INTO $table VALUES(?,?,datetime('now'),?)");
    $put->execute([$b['session'],$b['sequence'],$raw]);
    if (!$put->rowCount()) {
        $get=$db->prepare("SELECT payload FROM $table WHERE session=? AND sequence=?");
        $get->execute([$b['session'],$b['sequence']]);
        if ($get->fetchColumn()!==$raw) stopWith(409);
    }
    http_response_code(200); header('Content-Type: application/json');
    echo json_encode(['received'=>$b['session'],'sequence'=>$b['sequence']]);
} catch (Throwable $e) { stopWith(503); }
