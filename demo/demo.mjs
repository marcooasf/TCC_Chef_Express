// Roteiro da apresentação: o Playwright usa o Chef Express em duas janelas (Carla à esquerda, Ana à direita)
// enquanto a dupla narra. Cada passo espera um Enter no terminal. Uso: `npm run demo` (ou `npm run demo:video`).
// Precisa do MariaDB, da API (localhost:5094) e do front (localhost:4200) rodando, com o seed de desenvolvimento.
import { createInterface } from 'node:readline/promises';
import { spawnSync } from 'node:child_process';
import { mkdirSync, readdirSync } from 'node:fs';
import { chromium } from 'playwright';

const FRONT = process.env.DEMO_FRONT ?? 'http://localhost:4200';
const API = process.env.DEMO_API ?? 'http://localhost:5094/api';
const [SCREEN_W, SCREEN_H] = (process.env.DEMO_SCREEN ?? '1920x1080').split('x').map(Number);
const VIDEO = process.argv.includes('--video');
const HEADLESS = process.env.DEMO_HEADLESS === '1'; // only to test the script without opening windows
const PASSWORD = 'Senha123';
const CARLA = 'cliente@chefexpress.dev';
const ANA = 'chef@chefexpress.dev';

// ---------------------------------------------------------------------------------------------
// Preflight: everything the script needs, checked through the API before opening any window.
// ---------------------------------------------------------------------------------------------

async function api(path, { token, method = 'GET', body } = {}) {
  const response = await fetch(API + path, {
    method,
    headers: {
      'Content-Type': 'application/json',
      ...(token ? { Authorization: `Bearer ${token}` } : {}),
    },
    body: body ? JSON.stringify(body) : undefined,
  });
  if (!response.ok) throw new Error(`${method} ${path}: ${response.status}`);
  return response.json();
}

const today = new Date().toLocaleDateString('sv-SE', { timeZone: 'America/Sao_Paulo' }); // yyyy-MM-dd
const PERIODS = {
  Evening: { label: 'Noite', slug: 'noite' },
  Afternoon: { label: 'Tarde', slug: 'tarde' },
  Morning: { label: 'Manhã', slug: 'manha' },
};

async function preflight() {
  try {
    await fetch(FRONT, { method: 'HEAD' });
  } catch {
    throw new Error(`O front não responde em ${FRONT}. Rode "npm start" em frontend/.`);
  }
  const carla = await api('/auth/login', { method: 'POST', body: { email: CARLA, password: PASSWORD } }).catch(
    () => {
      throw new Error(`A API não respondeu em ${API} (ou a conta de teste não existe). Suba a API em Development.`);
    },
  );
  const ana = await api('/auth/login', { method: 'POST', body: { email: ANA, password: PASSWORD } });

  const { items } = await api('/professionals?city=Blumenau&pageSize=50');
  const anaProfile = items.find((p) => p.name === 'Ana Souza');
  if (!anaProfile) throw new Error('A Ana não aparece na busca de Blumenau.');
  const profile = await api(`/professionals/${anaProfile.id}`);

  // Today's paid order (demo seed): the end of the flow is shown with it.
  const anaOrders = await api('/orders', { token: ana.accessToken });
  const todayOrder = anaOrders.find((o) => o.date === today && o.status === 'Confirmed');
  if (!todayOrder)
    throw new Error(
      'Não há pedido pago de hoje entre Carla e Ana. Reinicie a API (o seed cria um por dia) ou recrie o banco.',
    );

  // A free day and period for the live order, not taken by an open order of Carla with Ana.
  const carlaOrders = await api('/orders', { token: carla.accessToken });
  const open = new Set(
    carlaOrders
      .filter((o) => ['AwaitingProposal', 'ProposalSent', 'AwaitingPayment'].includes(o.status))
      .map((o) => `${o.date}|${o.period}`),
  );
  let slot = null;
  for (const wanted of ['Evening', 'Afternoon', 'Morning']) {
    const day = profile.availableDates.find(
      (d) => d.date > today && d.periods.includes(wanted) && !open.has(`${d.date}|${wanted}`),
    );
    if (day) {
      slot = { date: day.date, period: wanted };
      break;
    }
  }
  if (!slot) throw new Error('A Ana não tem nenhum dia livre para o pedido ao vivo.');

  return { anaId: anaProfile.id, todayOrderId: todayOrder.id, slot, rating: profile.averageRating };
}

// ---------------------------------------------------------------------------------------------
// Windows and human-looking actions
// ---------------------------------------------------------------------------------------------

// A visible cursor (Playwright does not draw the mouse) that grows on click.
const CURSOR = `
  window.addEventListener('DOMContentLoaded', () => {
    const dot = document.createElement('div');
    dot.style.cssText = 'position:fixed;z-index:2147483647;width:22px;height:22px;margin:-11px 0 0 -11px;' +
      'border-radius:50%;background:rgb(196 85 45 / .45);border:2px solid #c4552d;pointer-events:none;' +
      'transition:transform .12s ease;left:-50px;top:-50px';
    document.body.appendChild(dot);
    addEventListener('mousemove', (e) => { dot.style.left = e.clientX + 'px'; dot.style.top = e.clientY + 'px'; }, true);
    addEventListener('mousedown', () => (dot.style.transform = 'scale(.7)'), true);
    addEventListener('mouseup', () => (dot.style.transform = 'scale(1)'), true);
  });
`;

async function openWindow(name, x) {
  const width = Math.floor(SCREEN_W / 2);
  const browser = await chromium.launch({
    headless: HEADLESS,
    args: [`--window-position=${x},0`, `--window-size=${width},${SCREEN_H}`, '--lang=pt-BR'],
  });
  const context = await browser.newContext({
    viewport: null, // the page follows the window size
    locale: 'pt-BR',
    timezoneId: 'America/Sao_Paulo',
    ...(VIDEO
      ? { recordVideo: { dir: `videos/${name}`, size: { width, height: SCREEN_H - 80 } } }
      : {}),
  });
  await context.addInitScript(CURSOR);
  const page = await context.newPage();
  page.setDefaultTimeout(15_000);
  return { browser, context, page };
}

const pause = (page, ms = 400) => page.waitForTimeout(ms);

/** Glides the cursor to the element (instead of jumping) and returns its center. */
async function moveTo(page, locator) {
  await locator.scrollIntoViewIfNeeded();
  const box = await locator.boundingBox();
  if (!box) throw new Error(`Elemento sem posição na tela: ${locator}`);
  const x = box.x + box.width / 2;
  const y = box.y + Math.min(box.height / 2, 24);
  await page.mouse.move(x, y, { steps: 18 });
  return { x, y };
}

async function click(page, locator) {
  await locator.waitFor({ state: 'visible' });
  await moveTo(page, locator);
  await pause(page, 150);
  await locator.click();
  await pause(page);
}

async function hover(page, locator, ms = 1200) {
  await moveTo(page, locator);
  await pause(page, ms);
}

/** Clicks where a person would: in an empty Material field the floating label covers the input, and a real
 * click there still focuses it (Playwright's own click refuses because the label "intercepts" it). */
async function focusField(page, locator) {
  await locator.waitFor({ state: 'visible' });
  const { x, y } = await moveTo(page, locator);
  await pause(page, 150);
  await page.mouse.click(x, y);
  await locator.focus();
}

async function type(page, locator, text) {
  await focusField(page, locator);
  await locator.fill('');
  await locator.pressSequentially(text, { delay: 45 });
  await pause(page, 250);
}

/** Money fields fill from the right (banking style): R$ 150,00 is typed as "15000". */
async function typeMoney(page, locator, reais) {
  await focusField(page, locator);
  await locator.press('ControlOrMeta+a');
  await locator.press('Backspace');
  await locator.pressSequentially(String(Math.round(reais * 100)), { delay: 70 });
  await pause(page, 250);
}

async function scroll(page, dy) {
  await page.mouse.wheel(0, dy);
  await pause(page, 700);
}

async function selectOption(page, fieldLabel, option) {
  await click(page, page.locator('mat-form-field', { hasText: fieldLabel }).locator('mat-select'));
  await click(page, page.locator('mat-option', { hasText: option }).first());
}

async function login(page, email) {
  await type(page, page.getByLabel('E-mail'), email);
  await type(page, page.getByLabel('Senha', { exact: true }), PASSWORD);
  await click(page, page.getByRole('button', { name: 'Entrar', exact: true }));
}

const button = (page, name) => page.getByRole('button', { name, exact: false }).first();

// ---------------------------------------------------------------------------------------------
// The script: one step per Enter
// ---------------------------------------------------------------------------------------------

function steps({ carla, ana, data }) {
  const period = PERIODS[data.slot.period];
  const day = Number(data.slot.date.slice(8));
  let liveOrderUrl = '';

  return [
    {
      title: 'Início: a identidade visual',
      say: 'Cores, ilustrações e os "dois lados da mesma moeda": comida de casa e chef profissional.',
      run: async () => {
        await carla.goto(`${FRONT}/`);
        await hover(carla, carla.locator('app-hero-duo .side.home'), 2200);
        await hover(carla, carla.locator('app-hero-duo .side.pro'), 2200);
        await scroll(carla, 650);
      },
    },
    {
      title: 'Busca com filtros combinados',
      say: `Cidade e período do dia (${period.label}): só aparece quem está livre.`,
      run: async () => {
        await click(carla, carla.getByRole('link', { name: 'Buscar profissionais' }).first());
        await type(carla, carla.getByLabel('Cidade'), 'Blumenau');
        await selectOption(carla, 'Período', period.label);
        await click(carla, carla.getByRole('button', { name: 'Buscar' }).first());
        await scroll(carla, 450);
      },
    },
    {
      title: 'Cards: etiquetas, fotos e notas',
      say: 'Mesmo tamanho; as etiquetas abrem ao passar o mouse; as notas vêm das avaliações.',
      run: async () => {
        await hover(carla, carla.locator('app-professional-card', { hasText: 'Juliana' }), 1800);
        await hover(carla, carla.locator('app-professional-card', { hasText: 'Ana Souza' }), 1500);
      },
    },
    {
      title: 'Perfil público da Ana',
      say: 'Habilidades, avaliações com nota média e o calendário com os dias livres.',
      run: async () => {
        await click(carla, carla.locator('app-professional-card', { hasText: 'Ana Souza' }));
        await carla.getByRole('heading', { name: 'Ana Souza' }).waitFor();
        await pause(carla, 800);
        await scroll(carla, 500);
        await pause(carla, 1200);
        await scroll(carla, -500);
      },
    },
    {
      title: `Carla escolhe o dia ${data.slot.date.split('-').reverse().slice(0, 2).join('/')}`,
      say: 'Sem login, o site pede pra entrar e volta pro pedido.',
      run: async () => {
        await click(
          carla,
          carla
            .locator('.mat-calendar-body-cell:not(.mat-calendar-body-disabled) .mat-calendar-body-cell-content')
            .getByText(String(day), { exact: true }),
        );
        await click(carla, button(carla, 'Solicitar para'));
        await carla.getByLabel('E-mail').waitFor();
        await login(carla, CARLA);
        await carla.getByRole('heading', { name: 'Conte o que você precisa' }).waitFor();
      },
    },
    {
      title: 'O pedido: período, tipo e modalidade',
      say: '"Leva tudo": a chef compra os ingredientes e o custo entra na proposta.',
      run: async () => {
        await click(carla, carla.locator('mat-button-toggle', { hasText: period.label }));
        await click(carla, carla.locator('mat-button-toggle', { hasText: 'Festa ou evento' }));
        await click(carla, carla.locator('mat-button-toggle', { hasText: 'Leva tudo' }));
        await type(carla, carla.getByLabel('Quantas pessoas'), '8');
        await type(carla, carla.getByLabel('Descrição'), 'Jantar de aniversário para 8 pessoas. Uma é vegetariana.');
        await click(carla, button(carla, 'Enviar pedido'));
        await carla.waitForURL(/\/pedidos\/[0-9a-f-]{36}/);
        liveOrderUrl = carla.url();
      },
    },
    {
      title: 'Ana recebe o pedido',
      say: 'Outra conta, outra janela: a chef vê o pedido e responde na conversa.',
      run: async () => {
        await ana.goto(`${FRONT}/entrar`);
        await login(ana, ANA);
        await click(ana, ana.getByRole('link', { name: 'Meus pedidos' }).first());
        await click(ana, ana.locator('a.item').first());
        await ana.getByRole('heading', { name: 'Conversa' }).waitFor();
        await type(ana, ana.getByLabel('Mensagem'), 'Oi Carla! Faço sim, com opção vegetariana. Já te mando a proposta.');
        await click(ana, ana.getByRole('button', { name: 'Enviar', exact: true }));
      },
    },
    {
      title: 'Proposta por hora',
      say: 'Horas × valor da hora (do perfil) + ingredientes; a prévia mostra o total e o que ela recebe.',
      run: async () => {
        await type(ana, ana.getByLabel('Horas de trabalho'), '3');
        await typeMoney(ana, ana.getByLabel('Custo dos ingredientes'), 150);
        await type(ana, ana.getByLabel('O que está incluído'), 'Entrada, prato principal, sobremesa e ingredientes.');
        await hover(ana, ana.locator('.preview').first(), 2200);
        await click(ana, button(ana, 'Enviar proposta'));
      },
    },
    {
      title: 'Carla aceita e paga',
      say: 'Pagamento simulado: confirma antes, e só o período do pedido fica reservado.',
      run: async () => {
        await carla.goto(liveOrderUrl);
        await hover(carla, carla.locator('dl.proposal'), 1800);
        await click(carla, button(carla, 'Aceitar proposta'));
        await click(carla, button(carla, 'Pagar'));
        await pause(carla, 1200);
        await click(carla, button(carla, 'Confirmar pagamento'));
        await carla.getByText('Pagamento confirmado').waitFor();
        await ana.reload();
      },
    },
    {
      title: 'O período some da busca',
      say: `A Ana não aparece mais nessa ${period.label.toLowerCase()}; os outros períodos do dia continuam livres.`,
      run: async () => {
        await carla.goto(`${FRONT}/buscar?cidade=Blumenau&data=${data.slot.date}&periodo=${period.slug}`);
        await pause(carla, 1000);
        await scroll(carla, 450);
      },
    },
    {
      title: 'No dia do serviço: Ana marca como realizado',
      say: 'Pedido de hoje, já pago (dados de demonstração).',
      run: async () => {
        await ana.goto(`${FRONT}/pedidos/${data.todayOrderId}`);
        await click(ana, button(ana, 'Marcar como realizado'));
      },
    },
    {
      title: 'Carla confirma e avalia',
      say: 'A avaliação só abre depois que os dois concordam que o serviço aconteceu.',
      run: async () => {
        await carla.goto(`${FRONT}/pedidos/${data.todayOrderId}`);
        await click(carla, button(carla, 'Confirmar que foi realizado'));
        await click(carla, carla.getByLabel('5 estrelas'));
        await type(carla, carla.getByLabel('Comentário (opcional)'), 'Jantar maravilhoso, minha mãe amou o peixe!');
        await click(carla, button(carla, 'Enviar avaliação'));
        await carla.getByText('Sua avaliação').waitFor();
      },
    },
    {
      title: 'A nota da Ana atualiza',
      say: `Era ${String(data.rating ?? '-').replace('.', ',')}; a nova avaliação entra na média e na lista.`,
      run: async () => {
        await carla.goto(`${FRONT}/profissionais/${data.anaId}`);
        await carla.getByRole('heading', { name: 'Ana Souza' }).waitFor();
        await pause(carla, 1000);
        await scroll(carla, 550);
      },
    },
  ];
}

// ---------------------------------------------------------------------------------------------

const rl = createInterface({ input: process.stdin, output: process.stdout });
let windows = [];

try {
  console.log('Conferindo API, front e dados de demonstração...');
  const data = await preflight();
  console.log(`OK. Pedido ao vivo: ${data.slot.date} (${PERIODS[data.slot.period].label}).`);
  if (VIDEO) mkdirSync('videos', { recursive: true });

  const carla = await openWindow('carla', 0);
  const ana = await openWindow('ana', Math.floor(SCREEN_W / 2));
  windows = [carla, ana];
  await carla.page.goto(`${FRONT}/`);
  await ana.page.goto(`${FRONT}/`);

  const all = steps({ carla: carla.page, ana: ana.page, data });
  for (const [index, step] of all.entries()) {
    console.log(`\n[${index + 1}/${all.length}] ${step.title}`);
    console.log(`   ${step.say}`);
    const answer = await rl.question('   Enter = executar, q = sair ');
    if (answer.trim().toLowerCase() === 'q') break;
    await step.run();
  }

  await rl.question('\nFim do roteiro. Enter fecha as janelas. ');
} catch (error) {
  console.error(`\n${error.message}`);
  process.exitCode = 1;
  if (windows.length) await rl.question('Enter fecha as janelas. ');
} finally {
  rl.close();
  for (const w of windows) await w.context.close(); // saves the videos
  for (const w of windows) await w.browser.close();
  if (VIDEO && windows.length) combineVideos();
}

/** Puts the two windows side by side in one file (needs ffmpeg on the PATH; otherwise keeps the two files). */
function combineVideos() {
  const latest = (dir) => readdirSync(`videos/${dir}`).filter((f) => f.endsWith('.webm')).sort().map((f) => `videos/${dir}/${f}`).at(-1);
  const [left, right] = [latest('carla'), latest('ana')];
  const out = `videos/demo-${new Date().toISOString().slice(0, 16).replace(/[:T]/g, '-')}.mp4`;
  const result = spawnSync('ffmpeg', ['-v', 'error', '-y', '-i', left, '-i', right, '-filter_complex',
    '[0:v][1:v]hstack=inputs=2:shortest=0[v]', '-map', '[v]', '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '23', out]);
  console.log(result.status === 0
    ? `Vídeo lado a lado: demo/${out} (as duas janelas separadas ficam em demo/videos/carla e demo/videos/ana).`
    : 'Vídeos em demo/videos/carla e demo/videos/ana (sem ffmpeg, não juntei os dois).');
}
