#!/usr/bin/env node
// Checks that documents use the terms of docs/glossary.md.
// Reads two tables from the glossary, under the headings "Words never used alone" and "Words not used", and reports
// every use that breaks them, with file, line and the term to write instead. Exits with 1 when it finds any.
//
//   node eng/check-terms.mjs [--glossary <path>] [--repository <name>] [--exclude <glob>]... <file or folder>...
//
// Not checked: fenced code, `code spans`, link targets, link reference definitions, words in double quotes, and the
// glossary itself. Dependency-free, so that any repository can run it against the kernel's glossary.
import { readFileSync, readdirSync, statSync } from 'node:fs';
import { join, resolve, relative } from 'node:path';
import { fileURLToPath } from 'node:url';

const args = process.argv.slice(2);
let glossaryPath = fileURLToPath(new URL('../docs/glossary.md', import.meta.url));
let repository = '';
const excludes = [];
const targets = [];
for (let i = 0; i < args.length; i++) {
    if (args[i] === '--glossary') glossaryPath = resolve(args[++i]);
    else if (args[i] === '--repository') repository = args[++i].toLowerCase();
    else if (args[i] === '--exclude') excludes.push(globToRegExp(args[++i]));
    else targets.push(args[i]);
}
if (targets.length === 0) targets.push('.');

function globToRegExp(glob) {
    const source = glob.replace(/[.+^${}()|[\]\\]/g, '\\$&').replace(/\*\*/g, '\u0000').replace(/\*/g, '[^/]*')
        .replace(/\u0000/g, '.*').replace(/\?/g, '.');
    return new RegExp(`(^|/)${source}$`);
}

// Reads the rows of the first table after a heading. Cells are split on | outside code spans.
function tableAfter(markdown, heading) {
    const lines = markdown.split('\n');
    const start = lines.findIndex(l => l.replace(/^#+\s*/, '').trim() === heading && l.startsWith('#'));
    if (start < 0) throw new Error(`The glossary has no heading "${heading}"`);
    const rows = [];
    let inTable = false;
    for (let i = start + 1; i < lines.length; i++) {
        const line = lines[i];
        if (line.startsWith('#')) break;
        if (!line.startsWith('|')) { if (inTable) break; continue; }
        inTable = true;
        if (/^\|\s*-/.test(line)) continue;
        rows.push(line.slice(1, line.lastIndexOf('|')).split('|').map(c => c.trim()));
    }
    return rows.slice(1);
}

const list = cell => cell.split(/,\s*/).map(s => s.replace(/`/g, '').trim()).filter(Boolean);
const glossary = readFileSync(glossaryPath, 'utf8');
const alone = tableAfter(glossary, 'Words never used alone').map(([word, allowed]) => ({ word, allowed: list(allowed) }));
const notUsed = tableAfter(glossary, 'Words not used').map(([word, instead, except]) => ({
    word, instead, except: list(except ?? '').map(s => s.toLowerCase()),
}));

const escape = s => s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
// A phrase matches its plural and possessive forms: every word may take s, es or 's.
const phrasePattern = phrase => phrase.split(/\s+/).map(w => `${escape(w)}(?:e?s|'s|s')?`).join('\\s+');

function files(target) {
    const path = resolve(target);
    if (statSync(path).isFile()) return [path];
    return readdirSync(path, { withFileTypes: true }).flatMap(entry => {
        if (entry.name.startsWith('.') || entry.name === 'node_modules' || entry.name === 'bin' || entry.name === 'obj') return [];
        const child = join(path, entry.name);
        return entry.isDirectory() ? files(child) : entry.name.endsWith('.md') ? [child] : [];
    });
}

// Blanks what is not prose, keeping the length of the line so that columns stay right.
function prose(line) {
    const blank = m => ' '.repeat(m.length);
    return line
        .replace(/`[^`]*`/g, blank)
        .replace(/\]\([^)]*\)/g, blank)
        .replace(/^\s*\[[^\]]+\]:\s*\S+.*$/, blank)
        .replace(/https?:\/\/\S+/g, blank)
        .replace(/"[^"\n]*"/g, blank);
}

const findings = [];
for (const file of targets.flatMap(files)) {
    const shown = relative(process.cwd(), file);
    if (resolve(file) === glossaryPath) continue;
    if (excludes.some(re => re.test(shown.replace(/\\/g, '/')))) continue;
    let fenced = false;
    readFileSync(file, 'utf8').split('\n').forEach((raw, index) => {
        if (raw.startsWith('```')) { fenced = !fenced; return; }
        if (fenced) return;
        let line = prose(raw);
        for (const { word, instead, except } of notUsed) {
            if (except.includes(repository)) continue;
            for (const m of line.matchAll(new RegExp(`\\b${phrasePattern(word)}\\b`, 'gi')))
                findings.push(`${shown}:${index + 1}:${m.index + 1}: "${m[0]}" is not used; write "${instead}"`);
        }
        for (const { word, allowed } of alone) {
            let masked = line;
            for (const phrase of [...allowed].sort((a, b) => b.length - a.length))
                masked = masked.replace(new RegExp(`\\b${phrasePattern(phrase)}\\b`, 'gi'), m => ' '.repeat(m.length));
            for (const m of masked.matchAll(new RegExp(`\\b${phrasePattern(word)}\\b`, 'gi')))
                findings.push(`${shown}:${index + 1}:${m.index + 1}: "${m[0]}" alone; write one of: ${allowed.join(', ')}`);
        }
    });
}

for (const f of findings) console.log(f);
console.log(findings.length === 0 ? 'Terms: no findings' : `Terms: ${findings.length} finding(s); see docs/glossary.md`);
process.exit(findings.length === 0 ? 0 : 1);
