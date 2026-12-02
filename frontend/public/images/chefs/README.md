# Fotos dos profissionais de teste

O seed de desenvolvimento (`DevSeedData`) aponta cada perfil para `/images/chefs/<arquivo>`.
Sem o arquivo, o card e o perfil mostram as iniciais.

Fotos do Unsplash (Unsplash License: uso livre, sem atribuição obrigatória):

| Arquivo              | Profissional (cenário)              | Foto |
|----------------------|-------------------------------------|------|
| `ana-souza.jpg`      | Marmitas fitness, jantar executivo  | https://unsplash.com/photos/nmJqPzLHrcc (Craig Whitehead) |
| `bruno-costa.jpg`    | Churrasqueiro de eventos            | https://unsplash.com/photos/zcEO0P2RgI0 |
| `juliana-alves.jpg`  | Confeitaria e vegana                | https://unsplash.com/photos/e7KYWU5luGg |
| `marcos-lima.jpg`    | Marmitas caseiras                   | https://unsplash.com/photos/ciF10nRBW7o |
| `helena-schmitt.jpg` | Cozinha alemã para eventos          | https://unsplash.com/photos/awUv7g7rK0c |
| `rafael-duarte.jpg`  | Chef de casamentos                  | https://unsplash.com/photos/4NQEvxW2_4w |
| `patricia-nunes.jpg` | Vegetariana e vegana                | https://unsplash.com/photos/ChnlTSkmw9Y |
| `lucia-ferreira.jpg` | Marmitas tradicionais               | https://unsplash.com/photos/7MAjXGUmaPw |
| `tiago-rocha.jpg`    | Churrasco e costela fogo de chão    | (pendente) https://unsplash.com/photos/ul_m5dHThaM ou https://unsplash.com/photos/FlFHtBtVIQ8 |
| `eduardo-pires.jpg`  | Jantares executivos                 | https://unsplash.com/photos/ou183Xu-VJI |

Formato: JPEG quadrado de 400×400, recortado no rosto, qualidade ~80
(`magick foto -resize 400x400^ -gravity center -extent 400x400 -strip -quality 80 nome.jpg`).
