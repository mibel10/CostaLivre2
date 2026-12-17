# Movimento de impulso e orientação da pose

Na raiz com .NET 8 e a revisão-base presente no Git:

```sh
python3 -B "Tools/QA/MovimentoDeImpulso/validar.py"
python3 -B "Tools/QA/MovimentoDeImpulso/validar.py" --medir
```

Use `--base SHA` se a mesma base local tiver outro identificador. O script
compila `MoverComImpulso` antes/depois e usa os auxiliares atuais de duração,
velocidade, altura e projeção horizontal nos dois lados. O ponto inicial e
a velocidade da cápsula, o pedido de movimento à sessão, o passo aceito e
os argumentos de orientação e pose são comparados em cada amostra.

A bancada cobre esquiva, gancho fixo ou preso a veículo, cancelamento,
limites de 1,5 e 30 m, câmera divergente no mergulho, fim de um impulso no
chão/teto/lateral, movimento livre e aplicação de limite da sala. Cada
perfil faz 240 mil passos com os mesmos dados nos dois lados. Nas duas
cargas, as projeções horizontais passaram respectivamente de 480 mil e
465.588 a 320 mil. A opção de medição alterna antes/depois e depois/antes
em Release, após aquecimento; compara a mediana e alocação gerenciada.
Não reproduz o PhysX, transições de câmera no Player nem os serviços da
partida e não mede FPS.
