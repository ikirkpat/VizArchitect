import * as ts from "typescript";
import { ArrayLoop, arrayLoopOf, loopTextOf } from "./arrayLoops";
import { flowLabels } from "./flowLabels";
import { HelperInliner } from "./helperInliner";
import { isNestedFunction, lambdaNameOf, nestedFunctionNameOf } from "./innerFunctions";
import { isJsxDecision, runsWhenFalse } from "./jsxSteps";
import { BranchJson, StepJson, StepKind, TargetJson } from "./output";
import { TargetResolver } from "./targetResolver";
import { canUseAMember, usedDeclarationOf } from "./usedMembers";

/**
 * Walks a member's code in the order it's written and notes its steps: each use of a member the
 * map shows, or of a member in another project or a package, and its decisions, loops, try blocks,
 * exits and inner functions. Steps are made without keys; `flowStepKeys.ts` fills them in.
 */
export class StatementSteps {
  private readonly skipped = new Set<ts.Node>();
  private readonly handledChains = new Set<ts.Node>();
  private readonly helpers = new HelperInliner();

  constructor(private readonly checker: ts.TypeChecker, private readonly targets: TargetResolver) {
  }

  /** The steps of a member's code, in the order they're written. */
  stepsOf(bodies: ts.Node[]): StepJson[] {
    return this.stepsIn(bodies);
  }

  private walk(node: ts.Node, into: StepJson[]): void {
    if (this.skipped.has(node) || ts.isTypeNode(node) || isWrittenElsewhere(node)) {
      return;
    }

    if (this.walkDecision(node, into) || this.walkBlock(node, into) || this.walkUse(node, into)) {
      return;
    }

    if (canUseAMember(node)) {
      this.addUse(node, into);
    }

    ts.forEachChild(node, child => this.walk(child, into));
  }

  // If chains, switches, ?:, ?., ?? and ??=; gives whether the node was one.
  private walkDecision(node: ts.Node, into: StepJson[]): boolean {
    if (ts.isIfStatement(node)) {
      this.addIfChain(node, into);
      return true;
    }

    if (ts.isSwitchStatement(node)) {
      this.addSwitch(node, into);
      return true;
    }

    if (ts.isConditionalExpression(node)) {
      this.addConditional(node, into);
      return true;
    }

    if (ts.isOptionalChain(node) && !this.handledChains.has(node)) {
      this.addOptionalChain(node, into);
      return true;
    }

    if (ts.isBinaryExpression(node) && isNullCoalescing(node.operatorToken.kind)) {
      this.addNullCheck(node, node.left, node.right, flowLabels.nullSuffix, into);
      return true;
    }

    if (ts.isBinaryExpression(node) && isJsxDecision(node)) {
      this.addJsxDecision(node, into);
      return true;
    }

    return false;
  }

  // Loops, try blocks and exits; gives whether the node was one.
  private walkBlock(node: ts.Node, into: StepJson[]): boolean {
    if (ts.isForStatement(node)) {
      this.addFor(node, into);
      return true;
    }

    if (ts.isForOfStatement(node) || ts.isForInStatement(node)) {
      this.walk(node.expression, into);
      into.push(loop(node, headerOf(node), this.stepsIn([node.statement])));
      return true;
    }

    if (ts.isWhileStatement(node)) {
      into.push(loop(node, textOf(node.expression), this.stepsIn([node.expression, node.statement])));
      return true;
    }

    if (ts.isDoStatement(node)) {
      into.push(loop(node, textOf(node.expression), this.stepsIn([node.statement, node.expression])));
      return true;
    }

    if (ts.isTryStatement(node)) {
      this.addTry(node, into);
      return true;
    }

    return this.walkExit(node, into);
  }

  private walkExit(node: ts.Node, into: StepJson[]): boolean {
    if (ts.isReturnStatement(node)) {
      this.addExit(node, node.expression, flowLabels.return, into);
      return true;
    }

    if (ts.isThrowStatement(node)) {
      this.addExit(node, node.expression, flowLabels.throw, into);
      return true;
    }

    if (ts.isBreakStatement(node)) {
      this.addExit(node, undefined, flowLabels.break, into);
      return true;
    }

    return false;
  }

  // Calls, `new` and inner functions written in place; gives whether the node was one.
  private walkUse(node: ts.Node, into: StepJson[]): boolean {
    if (ts.isCallExpression(node)) {
      this.addCall(node, into);
      return true;
    }

    if (ts.isNewExpression(node)) {
      const callIndex = this.addUse(node, into);
      this.addArguments(node.arguments ?? ts.factory.createNodeArray(), callIndex, into);
      return true;
    }

    if (ts.isArrowFunction(node) || ts.isFunctionExpression(node)) {
      into.push(innerFunction(node, lambdaNameOf(node), this.stepsIn([node.body])));
      return true;
    }

    return false;
  }

  // One decision for a whole if … else if … else chain. The conditions are read before it, since
  // they're worked out to pick a branch.
  private addIfChain(first: ts.IfStatement, into: StepJson[]): void {
    const branches: BranchJson[] = [];
    let current: ts.IfStatement | undefined = first;
    while (current !== undefined) {
      this.walk(current.expression, into);
      branches.push(branch(textOf(current.expression), this.stepsIn([current.thenStatement])));
      const elseStatement: ts.Statement | undefined = current.elseStatement;
      current = undefined;
      if (elseStatement !== undefined && ts.isIfStatement(elseStatement)) {
        current = elseStatement;
      } else if (elseStatement !== undefined) {
        branches.push(branch(flowLabels.else, this.stepsIn([elseStatement])));
      }
    }

    into.push(decision(first, textOf(first.expression), branches));
  }

  // One branch per group of cases sharing their code, without the break that ends it.
  private addSwitch(node: ts.SwitchStatement, into: StepJson[]): void {
    this.walk(node.expression, into);
    const branches: BranchJson[] = [];
    let labels: string[] = [];
    for (const clause of node.caseBlock.clauses) {
      labels.push(labelOf(clause));
      if (clause.statements.length === 0) {
        continue;
      }

      branches.push(branch(labels.join(flowLabels.labelSeparator), this.stepsIn(statementsOf(clause))));
      labels = [];
    }

    if (labels.length > 0) {
      branches.push(branch(labels.join(flowLabels.labelSeparator), []));
    }

    into.push(decision(node, textOf(node.expression), branches));
  }

  // `{a && <B />}` renders B when a holds; `{a || <B />}` when it doesn't.
  private addJsxDecision(node: ts.BinaryExpression, into: StepJson[]): void {
    this.walk(node.left, into);
    const condition = textOf(node.left);
    let label = condition;
    if (runsWhenFalse(node)) {
      label = flowLabels.else;
    }

    into.push(decision(node, condition, [branch(label, this.stepsIn([node.right]))]));
  }

  private addConditional(node: ts.ConditionalExpression, into: StepJson[]): void {
    this.walk(node.condition, into);
    const condition = textOf(node.condition);
    const whenTrue = branch(condition, this.stepsIn([node.whenTrue]));
    const whenFalse = branch(flowLabels.else, this.stepsIn([node.whenFalse]));
    into.push(decision(node, condition, [whenTrue, whenFalse]));
  }

  // `a?.b.c()`: the value before the first `?.` is read, then the rest of the chain runs only when
  // it isn't null.
  private addOptionalChain(node: ts.Node, into: StepJson[]): void {
    let current = node;
    while (!hasQuestionDot(current)) {
      this.handledChains.add(current);
      current = (current as ts.PropertyAccessExpression).expression;
    }

    this.handledChains.add(current);
    const value = (current as ts.PropertyAccessExpression).expression;
    this.addNullCheck(node, value, node, flowLabels.notNullSuffix, into);
  }

  // A ?. , ?? or ??= : the value is read first, then the rest runs only when it's (not) null.
  private addNullCheck(node: ts.Node, value: ts.Node, rest: ts.Node, suffix: string, into: StepJson[]): void {
    this.walk(value, into);
    const condition = textOf(value) + suffix;
    this.skipped.add(value);
    const restSteps = this.stepsIn([rest]);
    this.skipped.delete(value);
    into.push(decision(node, condition, [branch(condition, restSteps)]));
  }

  // The set-up runs once, before the loop; the condition, body and step run each time round.
  private addFor(node: ts.ForStatement, into: StepJson[]): void {
    if (node.initializer !== undefined) {
      this.walk(node.initializer, into);
    }

    const repeated: ts.Node[] = [];
    let text: string = flowLabels.forever;
    if (node.condition !== undefined) {
      repeated.push(node.condition);
      text = textOf(node.condition);
    }

    repeated.push(node.statement);
    if (node.incrementor !== undefined) {
      repeated.push(node.incrementor);
    }

    into.push(loop(node, text, this.stepsIn(repeated)));
  }

  // One try block, with the normal path, the catch and the finally as its branches.
  private addTry(node: ts.TryStatement, into: StepJson[]): void {
    const branches: BranchJson[] = [branch(flowLabels.try, this.stepsIn([node.tryBlock]))];
    if (node.catchClause !== undefined) {
      branches.push(branch(catchLabelOf(node.catchClause), this.stepsIn([node.catchClause.block])));
    }

    if (node.finallyBlock !== undefined) {
      branches.push(branch(flowLabels.finally, this.stepsIn([node.finallyBlock])));
    }

    into.push(step("TryBlock", node, null, flowLabels.try, null, branches));
  }

  // What's handed back or thrown is worked out before the member leaves.
  private addExit(node: ts.Node, value: ts.Node | undefined, keyword: string, into: StepJson[]): void {
    if (value !== undefined) {
      this.walk(value, into);
    }

    into.push(step("Exit", node, null, keyword, null, []));
  }

  // A call: what it's called on, the member it calls, then its arguments. Functions passed to it
  // are placed under it.
  private addCall(node: ts.CallExpression, into: StepJson[]): void {
    const arrayLoop = arrayLoopOf(node, this.checker);
    if (arrayLoop !== null) {
      this.addArrayLoop(node, arrayLoop, into);
      return;
    }

    const callee = node.expression;
    let callIndex = -1;
    if (ts.isPropertyAccessExpression(callee)) {
      this.walk(callee.expression, into);
      callIndex = this.addUse(callee.name, into);
    } else if (ts.isIdentifier(callee)) {
      callIndex = this.addUse(callee, into);
    } else {
      this.walk(callee, into);
    }

    this.addArguments(node.arguments, callIndex, into);
  }

  // The array and the call's other arguments are worked out first; the callback runs each time round.
  private addArrayLoop(node: ts.CallExpression, arrayLoop: ArrayLoop, into: StepJson[]): void {
    this.walk(arrayLoop.array, into);
    for (const argument of arrayLoop.otherArguments) {
      this.walk(argument, into);
    }

    into.push(loop(node, loopTextOf(arrayLoop, textOf), this.stepsIn([arrayLoop.callback.body])));
  }

  private addArguments(args: ts.NodeArray<ts.Expression>, callIndex: number, into: StepJson[]): void {
    const passed: StepJson[] = [];
    for (const argument of args) {
      if (ts.isArrowFunction(argument) || ts.isFunctionExpression(argument)) {
        this.walk(argument, passed);
      } else {
        this.walk(argument, into);
      }
    }

    if (passed.length === 0) {
      return;
    }

    if (callIndex < 0 || into[callIndex].kind !== "MemberUse") {
      into.push(...passed);
      return;
    }

    into[callIndex] = { ...into[callIndex], branches: [branch(null, passed)] };
  }

  // Notes the use of a member and gives its place in the list, or -1 when no step was added for it.
  private addUse(node: ts.Node, into: StepJson[]): number {
    const declaration = usedDeclarationOf(node, this.checker);
    if (declaration === null) {
      return -1;
    }

    if (isNestedFunction(declaration)) {
      return this.addNestedFunction(node, declaration, into);
    }

    if (this.targets.isHiddenHere(declaration)) {
      this.helpers.inline(declaration, code => this.walk(code, into));
      return -1;
    }

    const target = this.targets.locate(declaration);
    if (target === null) {
      return -1;
    }

    into.push(memberUse(node, target));
    return into.length - 1;
  }

  // A function written inside another is read where it's called, as an inner function holding its
  // steps; like a hidden helper, one already being read further up the same path is skipped.
  private addNestedFunction(call: ts.Node, nested: ts.FunctionDeclaration, into: StepJson[]): number {
    const steps: StepJson[] = [];
    const entered = this.helpers.inline(nested, code => this.walk(code, steps));
    if (!entered) {
      return -1;
    }

    into.push(innerFunction(call, nestedFunctionNameOf(nested), steps));
    return into.length - 1;
  }

  private stepsIn(nodes: ts.Node[]): StepJson[] {
    const steps: StepJson[] = [];
    for (const node of nodes) {
      this.walk(node, steps);
    }

    return steps;
  }
}

// What's read somewhere else, not where it's written: functions written inside the code (read
// where they're called), and declarations that hold no code to run.
function isWrittenElsewhere(node: ts.Node): boolean {
  return ts.isFunctionDeclaration(node)
    || ts.isInterfaceDeclaration(node)
    || ts.isTypeAliasDeclaration(node)
    || ts.isImportDeclaration(node);
}

function isNullCoalescing(kind: ts.SyntaxKind): boolean {
  return kind === ts.SyntaxKind.QuestionQuestionToken || kind === ts.SyntaxKind.QuestionQuestionEqualsToken;
}

function hasQuestionDot(node: ts.Node): boolean {
  if (ts.isPropertyAccessExpression(node) || ts.isElementAccessExpression(node) || ts.isCallExpression(node)) {
    return node.questionDotToken !== undefined;
  }

  return true;
}

// A clause's statements, without the break that ends it: that break only leaves the switch.
function statementsOf(clause: ts.CaseOrDefaultClause): ts.Node[] {
  const statements: ts.Node[] = [...clause.statements];
  const last = statements[statements.length - 1];
  if (last !== undefined && ts.isBreakStatement(last)) {
    statements.pop();
  }

  return statements;
}

function labelOf(clause: ts.CaseOrDefaultClause): string {
  if (ts.isDefaultClause(clause)) {
    return flowLabels.default;
  }

  return flowLabels.casePrefix + textOf(clause.expression);
}

function catchLabelOf(clause: ts.CatchClause): string {
  if (clause.variableDeclaration === undefined) {
    return flowLabels.catch;
  }

  return flowLabels.catch + " (" + textOf(clause.variableDeclaration) + ")";
}

// A for…of or for…in loop's header as written, such as "const item of items".
function headerOf(node: ts.ForOfStatement | ts.ForInStatement): string {
  let separator: string = flowLabels.inSeparator;
  if (ts.isForOfStatement(node)) {
    separator = flowLabels.ofSeparator;
  }

  return textOf(node.initializer) + separator + textOf(node.expression);
}

/** The code as written, on one line. */
export function textOf(node: ts.Node): string {
  return node.getText().split(/\s+/).filter(part => part !== "").join(" ");
}

/** The 1-based line a node is written on. */
export function lineOf(node: ts.Node): number {
  const sourceFile = node.getSourceFile();
  return sourceFile.getLineAndCharacterOfPosition(node.getStart()).line + 1;
}

/** A step with no key yet. */
export function step(kind: StepKind, node: ts.Node, target: TargetJson | null, text: string | null, name: string | null, branches: BranchJson[]): StepJson {
  return { key: "", kind: kind, target: target, text: text, name: name, line: lineOf(node), branches: branches };
}

/** A branch with its label (null for a loop's or inner function's body). */
export function branch(label: string | null, steps: StepJson[]): BranchJson {
  return { label: label, steps: steps };
}

function decision(node: ts.Node, text: string, branches: BranchJson[]): StepJson {
  return step("Decision", node, null, text, null, branches);
}

/** A loop holding its body's steps. */
export function loop(node: ts.Node, text: string, body: StepJson[]): StepJson {
  return step("Loop", node, null, text, null, [branch(null, body)]);
}

function innerFunction(node: ts.Node, name: string, body: StepJson[]): StepJson {
  return step("InnerFunction", node, null, null, name, [branch(null, body)]);
}

function memberUse(node: ts.Node, target: TargetJson): StepJson {
  return step("MemberUse", node, target, null, null, []);
}
