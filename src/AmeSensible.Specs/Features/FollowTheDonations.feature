Feature: Follow the donations
	In order to trust that my donation helped someone
	As a donor
	I want to know what became of it, and the administrators to look into the intermediaries who give no news

Background:
	Given the administrator "Admin"
	And "Restos" is an approved intermediary
	And "Alice" published the "Food" offer "Pasta 5 kg" at latitude 50.8503 and longitude 4.3517

Scenario: The donor knows its donation has been distributed, without knowing to whom
	Given "Carol" reported a Soul In Need at latitude 50.851 and longitude 4.352 needing "Food"
	And "Restos" collected the offer "Pasta 5 kg"
	When "Restos" distributes the offer "Pasta 5 kg" to the "Food" need
	Then "Alice" knows that the offer "Pasta 5 kg" has been distributed, but not to whom

Scenario: An intermediary is asked for news of a donation of food after 7 days
	Given "Restos" collected the offer "Pasta 5 kg"
	And 8 days have passed
	Then "Restos" is asked for news of the offer "Pasta 5 kg" since 1 days
	And "Alice" is asked for news of the offer "Pasta 5 kg" since 1 days
	And "Admin" is not warned about "Restos"

Scenario: Other donations can wait for 30 days
	Given "Alice" published the "Blanket" offer "10 blankets" at latitude 50.85 and longitude 4.35
	And "Restos" collected the offer "10 blankets"
	And 31 days have passed
	Then "Restos" is asked for news of the offer "10 blankets" since 1 days
	And "Admin" is not warned about "Restos"

Scenario: Publishing a donation again is not giving news of it
	Given "Restos" collected the offer "Pasta 5 kg"
	And 8 days have passed
	And "Restos" republishes the offer "Pasta 5 kg" at latitude 50.85 and longitude 4.35
	Then "Restos" is asked for news of the offer "Pasta 5 kg" since 1 days

Scenario: A donor is not asked for news of its own offer
	Given 60 days have passed
	Then nobody is asked for news of the offer "Pasta 5 kg"

Scenario: The administrators are warned when a donation sleeps for too long
	Given "Restos" collected the offer "Pasta 5 kg"
	And 14 days have passed
	Then "Admin" is warned about "Restos" because of "DormantStock"

Scenario: Telling what became of the donation ends the warning
	Given "Restos" collected the offer "Pasta 5 kg"
	And 14 days have passed
	When "Restos" declares the offer "Pasta 5 kg" lost because it is "Expired": ""
	Then "Admin" is not warned about "Restos"
	And nobody is asked for news of the offer "Pasta 5 kg"

Scenario: The administrators are warned about many losses
	Given "Restos" distributed 7 donations
	And "Restos" lost 3 donations
	Then "Admin" is warned about "Restos" because of "ManyLosses"

Scenario: Some losses are normal
	Given "Restos" distributed 8 donations
	And "Restos" lost 3 donations
	Then "Admin" is not warned about "Restos"

Scenario: The administrators are warned when an intermediary mostly helps the people it reported
	Given "Restos" distributed 5 donations to Souls In Need reported by "Restos"
	Then "Admin" is warned about "Restos" because of "SelfReportedSouls"

Scenario: Helping people reported by others is the normal case
	Given "Restos" distributed 5 donations to Souls In Need reported by "Carol"
	Then "Admin" is not warned about "Restos"

Scenario: The administrators are warned about the reported intermediaries
	Given "Restos" collected the offer "Pasta 5 kg"
	And "Alice" reports the offer "Pasta 5 kg" for "Resale"
	Then "Admin" is warned about "Restos" because of "AbuseReports"

Scenario: A dismissed report is forgotten
	Given "Restos" collected the offer "Pasta 5 kg"
	And "Alice" reports the offer "Pasta 5 kg" for "Resale"
	When "Admin" dismisses the report
	Then "Admin" is not warned about "Restos"
