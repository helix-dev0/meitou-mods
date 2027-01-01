// Copy buttons on code, and the filter of the type list.
for (const pre of document.querySelectorAll('pre')) {
  if (pre.textContent.trim().split('\n').length < 3) continue;
  const b = document.createElement('button'); b.className = 'copy'; b.type = 'button'; b.textContent = 'Copy';
  b.onclick = async () => { await navigator.clipboard.writeText(pre.querySelector('code').textContent); b.textContent = 'Copied'; setTimeout(() => b.textContent = 'Copy', 1500); };
  pre.append(b);
}
const find = document.getElementById('find');
if (find) document.querySelector('.text > p').after(find);
if (find) find.oninput = () => {
  const q = find.value.trim().toLowerCase();
  for (const tr of document.querySelectorAll('tbody tr')) tr.hidden = !tr.textContent.toLowerCase().includes(q);
};
// On a phone a settings table is a list; each value then needs its column's name.
for (const td of document.querySelectorAll('.set tbody td')) td.dataset.l = td.closest('table').rows[0].cells[td.cellIndex].textContent;
