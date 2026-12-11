Feature: Keep the needs of the Souls In Need up to date
	In order to help first those who need it most, and not to leave anyone waiting for help that will not come
	As the ÂmeSensible network
	I want urgent needs to come first, commitments to be limited in time and reports to follow the Soul In Need

Scenario: The Souls In Need with an urgent need are listed first
	Given "Alice" reported a Soul In Need at latitude 3.139900 and longitude 101.686855 needing "Food"
	And "Alice" reported a Soul In Need at latitude 3.149000 and longitude 101.686855 urgently needing "Medicine"
	When "Bob" searches Souls In Need within 2000 meters of latitude 3.139004 and longitude 101.686854
	Then 2 Souls In Need are listed
	And the first Soul In Need listed has an urgent need

Scenario: A Sensitive Soul adds an urgent need
	Given "Alice" reported a Soul In Need at latitude 3.139003 and longitude 101.686855 needing "Food"
	When "Bob" adds an urgent "Blanket" need to the Soul In Need
	Then the "Blanket" need is urgent
	And the "Food" need is not urgent

Scenario: A need taken charge of but not fulfilled in time is open again
	Given "Alice" reported a Soul In Need at latitude 3.139003 and longitude 101.686855 needing "Food"
	And "Bob" took charge of the "Food" need
	And 4 days have passed
	When the overdue taken charges are released
	Then the Soul In Need has an "Open" "Food" need
	And "Bob" no longer sees the exact position of the Soul In Need

Scenario: Taking charge of a need again extends the commitment
	Given "Alice" reported a Soul In Need at latitude 3.139003 and longitude 101.686855 needing "Food"
	And "Bob" took charge of the "Food" need
	And 2 days have passed
	And "Bob" took charge of the "Food" need
	And 2 days have passed
	When the overdue taken charges are released
	Then the Soul In Need has a "TakenCharge" "Food" need

Scenario: A report ends when two Sensitive Souls do not find the Soul In Need
	Given "Alice" reported a Soul In Need at latitude 48.856614 and longitude 2.352222 needing "Food"
	When "Bob" does not find the Soul In Need
	And "Carol" does not find the Soul In Need
	Then the Soul In Need is "Gone"
	And its exact position has been erased

Scenario: A Sensitive Soul reporting an absence twice counts once
	Given "Alice" reported a Soul In Need at latitude 48.856614 and longitude 2.352222 needing "Food"
	When "Bob" does not find the Soul In Need
	And "Bob" does not find the Soul In Need
	Then the Soul In Need is "Active"
	And the Soul In Need has 1 absence report

Scenario: A confirmed presence cancels the previous absence reports
	Given "Alice" reported a Soul In Need at latitude 48.856614 and longitude 2.352222 needing "Food"
	And "Bob" does not find the Soul In Need
	And "Carol" confirms the Soul In Need is still there
	When "Dave" does not find the Soul In Need
	Then the Soul In Need is "Active"
	And the Soul In Need has 1 absence report

Scenario: The reporter moves a Soul In Need who changed place
	Given "Alice" reported a Soul In Need at latitude 48.856614 and longitude 2.352222 needing "Food"
	When "Alice" moves the Soul In Need to latitude 48.860611 and longitude 2.337644
	Then "Alice" sees the exact position of the Soul In Need
	And "Bob" finds 1 Soul In Need within 300 meters of latitude 48.8606 and longitude 2.3376

Scenario: A Sensitive Soul who does not help the Soul In Need cannot move it
	Given "Alice" reported a Soul In Need at latitude 48.856614 and longitude 2.352222 needing "Food"
	When "Bob" moves the Soul In Need to latitude 48.860611 and longitude 2.337644
	Then the request is rejected as forbidden
