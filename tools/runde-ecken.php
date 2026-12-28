<?php
// Aufruf (ugdev): docker run --rm -u $(id -u):$(id -g) -v "$PWD/docs/screenshots:/w" --entrypoint php <xampp-image> /w/../../tools/runde-ecken.php /w/<bild>.png …
// Anlass 28.12.2026: beim Freistellen (Weiß-/Schwarz-Paar) blieben an den runden Ecken von Statusmeldung und Desktop-Leiste helle Zacken.
// Runde Ecken freigestellter Karten neu zeichnen: außerhalb transparent, Kantenpixel in Randfarbe mit Abdeckung als Alpha.
foreach (array_slice($argv, 1) as $d) {
    $im = imagecreatefrompng($d); imagealphablending($im, false); imagesavealpha($im, true);
    $w = imagesx($im); $h = imagesy($im);
    $a = fn($x, $y) => 127 - ((imagecolorat($im, $x, $y) >> 24) & 127);
    $ym = intdiv($h, 2); $xm = intdiv($w, 2);
    for ($xL = 0; $a($xL, $ym) < 125; $xL++); for ($xR = $w - 1; $a($xR, $ym) < 125; $xR--);
    for ($yT = 0; $a($xm, $yT) < 125; $yT++); for ($yB = $h - 1; $a($xm, $yB) < 125; $yB--);
    for ($t = 0; $a($xL + $t, $yT + $t) < 125; $t++);
    $R = $t / (1 - 1 / sqrt(2));
    $rand = imagecolorat($im, $xm, $yT) & 0xFFFFFF;          // Randfarbe an der geraden Oberkante
    $L = $xL; $T = $yT; $Rr = $xR + 1; $B = $yB + 1;           // Rechteck [L,Rr) x [T,B)
    $deckung = function ($x, $y) use ($L, $T, $Rr, $B, $R) {   // Anteil des Pixels innerhalb des abgerundeten Rechtecks
        $n = 0;
        for ($i = 0; $i < 4; $i++) for ($j = 0; $j < 4; $j++) {
            $px = $x + ($i + .5) / 4; $py = $y + ($j + .5) / 4;
            if ($px < $L || $px > $Rr || $py < $T || $py > $B) continue;
            $cx = min(max($px, $L + $R), $Rr - $R); $cy = min(max($py, $T + $R), $B - $R);
            if (($px - $cx) ** 2 + ($py - $cy) ** 2 <= $R * $R) $n++;
        }
        return $n / 16;
    };
    $k = (int)ceil($R) + 3; $geaendert = 0;
    foreach ([[$L - 3, $T - 3], [$Rr - $k + 3, $T - 3], [$L - 3, $B - $k + 3], [$Rr - $k + 3, $B - $k + 3]] as [$bx, $by])
        for ($y = $by; $y < $by + $k; $y++) for ($x = $bx; $x < $bx + $k; $x++) {
            if ($x < 0 || $y < 0 || $x >= $w || $y >= $h) continue;
            $cx = min(max($x + .5, $L + $R), $Rr - $R); $cy = min(max($y + .5, $T + $R), $B - $R);
            $dist = sqrt(($x + .5 - $cx) ** 2 + ($y + .5 - $cy) ** 2);
            if ($dist < $R - 1.5) continue;                       // innen: unverändert
            $c = $deckung($x, $y);
            // Schatten an dieser Stelle: Wert an der geraden Kante mit gleichem Abstand zur Karte (oben bzw. unten)
            $ab = max(0, (int)round($dist - $R));
            $sy = $y < $ym ? max(0, $T - 1 - $ab) : min($h - 1, $B + $ab);
            $sc = imagecolorat($im, $xm, $sy); $sa = (127 - (($sc >> 24) & 127)) / 127;
            // Randfarbe mit Abdeckung $c über den Schatten legen
            $na = $c + $sa * (1 - $c);
            $mix = function ($k) use ($rand, $sc, $c, $sa, $na) { return $na <= 0 ? 0 : (int)round(((($rand >> $k) & 255) * $c + (($sc >> $k) & 255) * $sa * (1 - $c)) / $na); };
            $neu = ((127 - (int)round($na * 127)) << 24) | ($mix(16) << 16) | ($mix(8) << 8) | $mix(0);
            imagesetpixel($im, $x, $y, $neu); $geaendert++;
        }
    imagepng($im, $d, 9);
    printf("%-28s Karte %d,%d–%d,%d  Radius %.1f  %d Pixel neu\n", basename($d), $L, $T, $Rr, $B, $R, $geaendert);
}
