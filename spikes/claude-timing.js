// 설계서 13장 9. Claude Code처럼 node에서 Git Bash를 `bash -c "<명령>"`으로 실행하고,
// 'close'(출력 끝과 종료)까지의 시간과 출력이 입력과 같은지를 잰다.
// 사용: node spikes/claude-timing.js "<bash.exe>" <입력 JSON> <횟수> "<명령>"
const { spawn } = require('child_process');
const fs = require('fs');

const [, , bashPath, samplePath, countText, command] = process.argv;
const input = fs.readFileSync(samplePath);
const count = Number(countText);

function runOnce() {
  return new Promise((resolve) => {
    const started = process.hrtime.bigint();
    const child = spawn(bashPath, ['-c', command], { stdio: ['pipe', 'pipe', 'pipe'] });
    const chunks = [];
    child.stdout.on('data', (chunk) => chunks.push(chunk));
    child.stderr.on('data', () => {});
    child.stdin.on('error', () => {}); // 자식이 입력을 다 읽기 전에 끝나도(EPIPE) 측정을 멈추지 않는다
    child.on('close', (code) => {
      const ms = Number(process.hrtime.bigint() - started) / 1e6;
      resolve({ ms, code, output: Buffer.concat(chunks) });
    });
    child.stdin.end(input);
  });
}

(async () => {
  const times = [];
  for (let i = 0; i < count; i++) {
    const result = await runOnce();
    times.push(result.ms);
    if (result.code !== 0 || !result.output.equals(input)) {
      console.log(`MISMATCH run ${i + 1}: exit ${result.code}, ${result.output.length} bytes`);
    }
  }
  times.sort((a, b) => a - b);
  const pick = (i) => times[i].toFixed(0);
  // 중앙값은 tee-tests.sh와 같이 아래쪽 중앙(20회면 10번째, 12회면 6번째)
  console.log(`min ${pick(0)} / median ${pick((times.length - 1) >> 1)} / max ${pick(times.length - 1)} ms : ${command}`);
})();
