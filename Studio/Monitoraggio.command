#!/bin/zsh
# Monitor locale in sola lettura; apre sempre la cronologia modificata più di recente.
setopt null_glob
dir="${1:-$HOME/Library/Application Support/DefaultCompany/horror-audio/ProvePompa/Monitoraggio}"
printf 'MONITOR PROVA POMPA\nIn attesa di una prova con T. Ctrl+C per chiudere.\n'
file=''
last=0
while true; do
  logs=("$dir"/*-cronologia.csv(Nom))
  if (( ${#logs} )); then
    if [[ "$file" != "$logs[1]" ]]; then
      file="$logs[1]"
      last=1
      printf '\nSessione %s\n' "${file:t}"
    fi
    count=$(wc -l < "$file")
    if (( count > last )); then
      sed -n "$((last+1)),${count}p" "$file" | awk -F, '
        $6 == "campione" {
          if (int($5) % 2 == 0 && $5 - int($5) < .15)
            printf "  prova %s | %5.1f s | %5.1f m | vista %3.0f° | pompa sx/dx %s / %s dBFS\n", $2,$5,$11,$10,($13==""?"n.d.":$13),($14==""?"n.d.":$14)
          next
        }
        {printf "  prova %s | %5.1f s | %s %s\n",$2,$5,$6,$7}
      '
      last=$count
    fi
  fi
  sleep 1
done
