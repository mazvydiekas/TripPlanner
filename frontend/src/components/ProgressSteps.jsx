import styles from '../styles/ProgressSteps.module.css'

// Three dots that jump one after another, shown on the step happening now
function Dots() {
  return (
    <span className={styles.dots} aria-hidden="true">
      <span /><span /><span />
    </span>
  )
}

// Live list of the agent's progress messages: done ones ticked, the last one has jumping dots
function ProgressSteps({ steps }) {
  return (
    <ol className={styles.steps} aria-live="polite">
      {steps.length === 0 && (
        <li className={`${styles.step} ${styles.current}`}><Dots />Starting…</li>
      )}
      {steps.map((text, i) => {
        const isCurrent = i === steps.length - 1
        return (
          <li key={i} className={`${styles.step} ${isCurrent ? styles.current : ''}`}>
            {isCurrent && <Dots />}
            {text}
          </li>
        )
      })}
    </ol>
  )
}

export default ProgressSteps